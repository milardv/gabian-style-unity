import {build} from 'esbuild';
await build({entryPoints:['Assets/WebGLTemplates/Gabian/multiplayer.js'],outfile:'Assets/WebGLTemplates/Gabian/multiplayer.bundle.js',bundle:true,minify:true,platform:'browser',format:'iife',legalComments:'eof'});
