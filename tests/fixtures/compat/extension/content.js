const target=document.querySelector('#extension');
if(target)chrome.runtime.sendMessage('ash-fixture-ping',response=>{
  target.textContent=chrome.runtime.lastError?'Extension worker unavailable.':
    response?.ok?'Extension content script, worker and storage passed.':'Extension storage/worker check failed.';
});
