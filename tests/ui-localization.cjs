const fs=require('fs'),path=require('path'),vm=require('vm'),assert=require('assert/strict');
const root=path.join(__dirname,'..'),catalog=JSON.parse(fs.readFileSync(path.join(root,'tools/localization/ja-ui.json'),'utf8')).Texts;
function context(lang){const c={window:{Android:{getLanguage:()=>lang}},Android:{getLanguage:()=>lang},document:{addEventListener:()=>{}}};vm.createContext(c);vm.runInContext(fs.readFileSync(path.join(root,'android/assets/i18n.js'),'utf8'),c);return c.window.I18n;}
const ja=context('ja'),zh=context('zh'),cs=fs.readFileSync(path.join(root,'desktop/src/Localization.cs'),'utf8'),native=fs.readFileSync(path.join(root,'android/src/cn/local/starward/L10n.java'),'utf8');
const pc=JSON.parse(JSON.parse(cs.match(/Texts=J.Json.Deserialize<Dictionary<string,string>>\(("(?:\\.|[^"\\])*")\)/)[1])),java={};
for(const m of native.matchAll(/texts.put\(("(?:\\.|[^"\\])*"),("(?:\\.|[^"\\])*")\);/g))java[JSON.parse(m[1])]=JSON.parse(m[2]);
assert.deepEqual(pc,catalog);assert.deepEqual(java,catalog);assert(Object.keys(catalog).length>800);
for(const [from,to] of Object.entries(catalog)){assert.equal(ja.t(from),to,from);assert.equal(zh.t(from),from);}
for(const from of ['全部队友','全部对手','当日场数 / 胜率','快速刷新战绩','全量刷新战绩','请选择有效战绩 JSON。','简体中文'])assert.notEqual(ja.t(from),from);
assert.equal(ja.t('8 场 · 5 胜 / 3 负'),'8 戦 · 5 勝 / 3 敗');assert.equal(ja.role({Id:'1',Name:'小玲'}),'シャオリン');assert.equal(ja.role({Id:'missing',Name:'新角色'}),'新角色');
const ui=fs.readFileSync(path.join(root,'android/assets/app.js'),'utf8');assert(ui.includes('<option data-i18n-skip value="'));const source=fs.readFileSync(path.join(root,'android/assets/i18n.js'),'utf8');assert(!source.includes(',#opponentSelect,#teamMate'));
const read=f=>fs.readFileSync(path.join(root,f),'utf8');
const overlay=read('tools/localization/export-ui-i18n.js').replace('const texts={};',()=> 'const texts='+JSON.stringify(catalog)+';');
const overlap=read('tools/official/latest-overlap.js'),manual='tools/official/官网导出助手.js';
for(const name of ['export-ui-i18n.js','latest-overlap.js'])assert(!fs.existsSync(path.join(root,'android/assets',name)));
for(const file of ['android/assets/export-mobile.js','tools/official/自动刷新战绩.js',manual]){
 const s=read(file);
 assert(s.startsWith(overlay),file);
 assert.equal(s.split(overlap).length,file===manual?1:2,file);
 new vm.Script(s);
}
assert(overlay.includes('xzy-season-export-progress'));assert(!overlay.includes('localStorage.setItem'));
for(const lang of ['ja','zh']){
 const html=read('tools/official/官网导出指南'+(lang==='ja'?'-ja':'')+'.html');
 const url=html.match(/id="bookmark"[^>]*href="([^"]*)"/)[1];
 assert.equal(decodeURIComponent(url),'javascript:void(async()=>{window.__xzyUiLanguage='+JSON.stringify(lang)+';'+read(manual)+'})();');
 assert.equal(html.split(url).length,2,'one bookmark payload per guide');
 const field={hidden:true},bookmark={getAttribute:key=>key==='href'?url:null};
 vm.runInNewContext(html.match(/<script>(.*?)<\/script>/s)[1],{document:{getElementById:id=>({address:field,bookmark})[id]}});
 assert.equal(field.value,url);
 assert.equal(field.hidden,false);
}
console.log('PASS complete Japanese catalog: '+Object.keys(catalog).length+' entries shared by Windows, Android WebView and native Android; Chinese fallback, character names, nickname protection and acquisition overlays.');
