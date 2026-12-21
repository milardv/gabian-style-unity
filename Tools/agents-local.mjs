import {randomBytes} from 'node:crypto';
import {CodexConnection} from './agents-codex.mjs';
import {AgentSession, validateSettings} from './agents-session.mjs';

export function localRequest(req) {
  const host = req.headers.host || '';
  return /^(localhost|127\.0\.0\.1|\[::1\])(?::\d+)?$/.test(host) &&
    ['127.0.0.1', '::1', '::ffff:127.0.0.1'].includes(req.socket.remoteAddress) &&
    (!req.headers.origin || req.headers.origin === `http://${host}`);
}
export function attachAgents(server, {createConnection = () => new CodexConnection()} = {}) {
  const sessions = new Map(); let catalog = null; let catalogAt = 0; let loading = null;
  const reply = (res, status, body) => {
    res.writeHead(status, {'Content-Type': 'application/json; charset=utf-8', 'Cache-Control': 'no-store', 'X-Content-Type-Options': 'nosniff'});
    res.end(JSON.stringify(body));
  };
  async function models() {
    if (catalog && Date.now() - catalogAt < 60000) return catalog;
    if (loading) return loading;
    loading = (async () => {
      const connection = createConnection();
      try {
        await connection.start(); const list = []; let cursor;
        do { const result = await connection.request('model/list', {limit: 100, ...(cursor ? {cursor} : {})}); list.push(...result.data); cursor = result.nextCursor; } while (cursor);
        catalog = list.map(m => ({model: m.model, name: m.displayName || m.model, isDefault: m.isDefault, efforts: (m.supportedReasoningEfforts || []).map(e=>e.reasoningEffort)})); catalogAt = Date.now(); return catalog;
      } finally { try { await connection.close(); } finally { loading = null; } }
    })();
    return loading;
  }
  const sweeper = setInterval(() => {
    for (const [token, record] of sessions) if (Date.now() - record.session.leaseAt > 12000) {
      record.session.stop('Partie déconnectée.');
      if (Date.now() - record.session.leaseAt > 120000) { void record.session.close(); sessions.delete(token); }
    }
  }, 3000); sweeper.unref();
  server.on('close', () => { clearInterval(sweeper); for (const r of sessions.values()) void r.session.close(); });
  async function handle(req, res) {
    if (!localRequest(req)) { reply(res, 403, {error: 'Les agents IA sont disponibles sur localhost uniquement.'}); return; }
    try {
      const pathname = new URL(req.url, 'http://local').pathname;
      if (pathname === '/api/agents/config' && req.method === 'GET') { reply(res, 200, {models: await models(), provider: 'codex', maxAgents: 12}); return; }
      let body = {};
      if (req.method === 'POST') {
        let raw = ''; for await (const chunk of req) { raw += chunk; if (Buffer.byteLength(raw) > 65536) throw Error('Requête trop volumineuse.'); }
        body = JSON.parse(raw || '{}');
      }
      if (pathname === '/api/agents/start' && req.method === 'POST') {
        if (sessions.size >= 4) throw Error('Quatre sessions maximum. Arrête une session existante.');
        const settings = validateSettings(body, await models()); const connection = createConnection();
        try { await connection.start(); } catch (error) { await connection.close(); throw error; }
        const session = new AgentSession(connection, settings); const token = randomBytes(32).toString('hex');
        sessions.set(token, {session}); reply(res, 201, {token, ...session.snapshot()}); return;
      }
      const token = req.headers.authorization?.replace(/^Bearer /, '') || body.token;
      const record = sessions.get(token); if (!record) { reply(res, 401, {error: 'Session d’agents introuvable.'}); return; }
      const session = record.session;
      if (req.method === 'POST' && pathname === '/api/agents/observe') session.observe(body);
      else if (req.method === 'POST' && pathname === '/api/agents/goal') session.setGoal(body.id, body.goal);
      else if (req.method === 'POST' && pathname === '/api/agents/chat') session.chat(body.target, body.message);
      else if (req.method === 'POST' && pathname === '/api/agents/stop') body.id ? session.stopAgent(body.id) : session.stop();
      else if (req.method === 'POST' && pathname === '/api/agents/close') { await session.close(); sessions.delete(token); }
      else if (!(req.method === 'GET' && pathname === '/api/agents/state')) { reply(res, 404, {error: 'Action inconnue.'}); return; }
      reply(res, 200, session.snapshot());
    } catch (error) { reply(res, 400, {error: error.code === 'ENOENT' ? 'Codex CLI introuvable. Installe Codex puis connecte-toi avec codex login.' : error.message}); }
  }
  return (req, res) => {
    if (!req.url.startsWith('/api/agents/')) return false;
    void handle(req, res); return true;
  };
}
