(() => {
 if(location.origin!=='https://sudocode.chat'||!/^\/dashboard(?:\/overview)?\/?$/.test(location.pathname)) return null;
 const labels=[['当前余额','Current Balance'],['历史使用情况','Historical Usage'],['请求计数','Request Count']];
 const spans=Array.from(document.querySelectorAll('span.line-clamp-2,span'));
 const result=labels.map(pair=>{
   const head=spans.find(s=>pair.includes(s.textContent.trim()) && s.getClientRects().length);
   const card=head?.closest('.group.flex.flex-col') || head?.parentElement?.parentElement?.parentElement;
   const value=card?.querySelector('.font-mono.tabular-nums')?.textContent.trim();
   return value && value.length < 36 && /[0-9]/.test(value) && /^[¥￥$€£₩\s0-9,.+\-−A-Za-z万亿]+$/u.test(value) ? value : null;
 });
 return result.every(Boolean)?result:null;
})()
