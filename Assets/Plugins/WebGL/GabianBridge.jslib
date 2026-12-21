mergeInto(LibraryManager.library, {
 GabianAgentsReport: function(ptr) { if(window.gabianAgentsReport)window.gabianAgentsReport(JSON.parse(UTF8ToString(ptr))); },
 GabianMultiplayerState: function(ptr) { if(window.gabianMultiplayerState)window.gabianMultiplayerState(JSON.parse(UTF8ToString(ptr))); },
 GabianMultiplayerLabels: function(ptr) { if(window.gabianMultiplayerLabels)window.gabianMultiplayerLabels(JSON.parse(UTF8ToString(ptr))); },
 GabianReport: function(ptr) { if(window.gabianReport)window.gabianReport(JSON.parse(UTF8ToString(ptr))); }
});
