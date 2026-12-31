/* SPDX-License-Identifier: GPL-3.0-only */
(()=>{
window.__panelObserver?.disconnect();document.querySelectorAll("[data-db-brand]").forEach(e=>e.removeAttribute("data-db-brand"));document.getElementById('db-nav-list')?.remove();
const models='[data-model-selection-label],[class*="ModelPickerTriggerModelText-"],[data-composer-navigation-target="reasoning"] .truncate,[role^="menuitem"] .truncate,[role="option"] .truncate';
const head='[data-sidebar-navigation-root] [class*="navigation-header"] button[aria-haspopup="menu"],button[aria-label^="切换模式，当前模式"]';
function update(){
const nav=document.querySelector('[data-sidebar-navigation-root] nav')||document.querySelector('[data-sidebar-navigation-root]');
const header=nav?.querySelector('[class*="header-"]');
const buttons=header?[...header.querySelectorAll('button:not(#db-nav-list button)')]:[];
let group;
for(const b of buttons){
 const label=b.querySelector('[class*="content-"]');
 if(!label)continue;
 const name=label.textContent.trim();
 if(/^(新聊天|新对话|dot)$/i.test(name)){
 group=b.closest('[class*="gap-nav-row-gap"]');
 if(name.toLowerCase()==='dot')label.dataset.dbDot='';label.dataset.dbName=name.toLowerCase()==='dot'?'__DOT__':'新工作任务';
 }
}
if(group&&!group.querySelector('#db-nav-list')){
 group.dataset.dbNav='';
 const list=document.createElement('div');list.id='db-nav-list';
 const find=key=>{
 if(key==='新聊天')return buttons.find(b=>/^(新聊天|新对话)$/.test(b.textContent.trim()));
 if(key==='插件'||key==='资料空间')return nav.querySelector(key==='插件'?'[data-sidebar-destination="builtin:skills"]':'[data-sidebar-destination="builtin:space"]');
 return null;
 };
 for(const [name,key,path] of [
 ['新对话','新聊天','M21 11a9 9 0 0 1-12 8.5L3 22l1.5-6A9 9 0 1 1 21 11Z'],
 ['创作','','M12 3a9 9 0 1 0 0 18c4 0 0-6 4-6h2c6 0 3-12-6-12ZM7 11h.5M11 7h.5M16 8h.5'],
 ['工作台','','M12 2l4 7H8ZM3 14h7v7H3ZM17 14a3.5 3.5 0 1 1 0 7 3.5 3.5 0 0 1 0-7'],
 ['定时任务','自动化','M21 12a9 9 0 1 1-18 0 9 9 0 0 1 18 0ZM12 7v5h4'],
 ['插件 · 技能','插件','M2 8l10-6 10 6-10 6ZM7 11l-5 4 10 6 10-6-5-4'],
 ['资料库','资料空间','M4 7h12v14H4ZM8 6V3h12v14h-3'],
 ['更多','更多','M4 12h1m6 0h1m6 0h1']]){
 const row=document.createElement('button');row.type='button';
 row.innerHTML='<svg viewBox="0 0 24 24"><path d="'+path+'"/></svg>'+name+(name==='创作'?'<small>新</small>':'');
 if(key&&find(key)){row.onclick=()=>find(key)?.click()}else{row.disabled=true;row.title='主题装饰'}
 list.append(row);
 }
 group.append(list);
}

for(const el of document.querySelectorAll(models)){
 if(el.childElementCount){el.removeAttribute("data-db-model");continue} const t=el.textContent.trim();
 if(!(/^GPT[- ]?\d+(?:\.\d+)*(?:[- ][\w.]+)*$/i.test(t)||(el.closest('[data-composer-navigation-target],[role=menu],[role=listbox],[data-model-selection-label]')&&/^\d+(?:\.\d+)+(?:[- ](?:Astra|Sol|Terra|Luna|Codex|Mini|Nano|Pro))*$/i.test(t)))){el.removeAttribute('data-db-model');continue}
 const label=t.replace(/^(?:GPT[- ]?)?/i,'__MODEL__ ').replace(/\b(Astra|Sol|Terra|Luna|Codex|Mini|Nano|Pro)\b/gi,k=>({astra:'群星',sol:'太阳',terra:'大地',luna:'月亮',codex:'工作',mini:'迷你',nano:'微型',pro:'专业'}[k.toLowerCase()]));
 if(el.dataset.dbModel!==label)el.dataset.dbModel=label;
 }
 for(const b of document.querySelectorAll(head)){
 const t=(b.getAttribute('aria-label')||'')+' '+b.textContent;
 if(!/Codex|ChatGPT/i.test(t))continue;
 const el=b.querySelector('span:has(> .sr-only):has(> svg),span.font-sans:has(> svg),span[class*="text-heading-sm"]')||b.querySelector('span');
 if(el)el.dataset.dbBrand=/Codex/i.test(t)?'__WORK__':'__APP__';
 }
}
let pending=false;
const obs=new MutationObserver(list=>{
 if(pending||!list.some(m=>m.type==='attributes'||m.target.parentElement?.closest('[data-model-selection-label],[data-composer-navigation-target="reasoning"],[role=menu],[role=listbox],[class*="navigation-header"]')||Array.from(m.addedNodes).some(n=>n.nodeType===1&&(n.matches(models+','+head+',[class*=header-]')||n.querySelector('[class*=header-]')||n.querySelector(models+','+head)))))return;
 pending=true;setTimeout(()=>{pending=false;update()},90)
});
obs.observe(document.body,{childList:true,subtree:true,characterData:true,attributes:true,attributeFilter:['aria-label']});
window.__panelObserver=obs;update();
})()
