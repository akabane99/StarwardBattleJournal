/* Surface colors fade; text, icons and the selected artwork retain full opacity. */
(function(root){'use strict';
const html=document.documentElement,values={light:30,dark:30};
function normalize(value){if(value==null||String(value).trim()==='')return 30;const number=Number(value);return Number.isFinite(number)?Math.max(0,Math.min(100,Math.round(number))):30;}
function set(theme,value,persist){if(!Object.prototype.hasOwnProperty.call(values,theme))return;const n=normalize(value);values[theme]=n;html.style.setProperty('--'+theme+'-surface-alpha',String((100-n)/100));html.style.setProperty('--'+theme+'-settlement-alpha',String((100-Math.max(0,n-10))/100));const input=document.getElementById(theme+'Transparency');if(![...input.options].some(o=>o.value===String(n)))input.add(new Option(n+'%',String(n)));input.value=String(n);if(persist&&typeof Android.setThemeTransparency==='function')Android.setThemeTransparency(theme,n);}
for(const theme of ['light','dark']){const input=document.getElementById(theme+'Transparency');for(let n=0;n<=100;n+=5)input.add(new Option(n+'%',String(n)));set(theme,typeof Android.getThemeTransparency==='function'?Android.getThemeTransparency(theme):30,false);input.onchange=()=>set(theme,input.value,true);}
root.ThemeTransparency={set,normalize,values};
})(window);
