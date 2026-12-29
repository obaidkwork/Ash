chrome.runtime.onMessage.addListener((message, sender, sendResponse) => {
  if (message !== 'ash-fixture-ping') return;
  chrome.storage.local.set({ashFixturePing:true}, () => {
    if (chrome.runtime.lastError) { sendResponse({ok:false}); return; }
    chrome.storage.local.get('ashFixturePing', result => sendResponse({ok:result.ashFixturePing===true}));
  });
  return true;
});
