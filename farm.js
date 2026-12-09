"use strict";
const key = "harvest-era-demo-v1";
const seasons = ["春", "夏", "秋", "冬"];
const phases = ["捡贝壳", "基础种植", "读懂属性", "人工授粉", "修复穿越器", "三系制种", "两系制种", "本轮完成"];
const fathers = {
  river: {name:"河湾系", seeds:4, maturity:6},
  hill: {name:"山前系", seeds:2, maturity:4}
};
const places = {
  valley: {name:"凉谷", weather:["凉", "暖", "凉", "休耕"]},
  shore: {name:"暖岸", weather:["暖", "暖", "暖", "休耕"]}
};
const $ = id => document.getElementById(id);
function fresh() {
  return {phase:0, cash:0, job:0, at:0, father:"river", a:0, f1:0, region:"valley", season:0,
    cycle:0, used:{}, layout:false, logs:["来到火山脚下。先捡一些贝壳，换种植工具。"]};
}
function read() {
  try { return JSON.parse(localStorage.getItem(key)) || fresh(); }
  catch { return fresh(); }
}
let s = read();
let lastWork = 0;
function save() {
  try { localStorage.setItem(key, JSON.stringify(s)); }
  catch { $("notice").textContent = "浏览器禁用了本地存档。"; }
}
function record(message) {
  s.logs = [message, ...s.logs].slice(0, 6);
  $("notice").textContent = message;
}
function button(id, label, enabled = true, primary = false) {
  return '<button data-act="' + id + '"' + (enabled ? "" : " disabled") +
    (primary ? ' class="primary"' : "") + ">" + label + "</button>";
}
function select(id, values, value) {
  return '<select id="' + id + '">' + Object.entries(values).map(([k, v]) =>
    '<option value="' + k + '"' + (k === value ? " selected" : "") + ">" + v.name + "</option>").join("") + "</select>";
}
function plot(icon, title, detail) {
  return '<div class="plot"><b aria-hidden="true">' + icon + '</b>' + title + '<div class="hint">' + detail + '</div></div>';
}
function temp() { return places[s.region].weather[s.season]; }
function ancientCropReady() { return s.ancientCrop && Date.now() >= s.ancientCrop.readyAt; }
function fieldUsed() { return s.used?.[s.region] === (s.cycle || 0); }
function cropTimer() { return '<p id="timer"></p><progress id="growth" max="8" value="0" aria-label="生长进度"></progress>'; }
function render() {
  const p = s.phase;
  $("era").textContent = p < 5 ? "原始社会 · 火山脚下" : "古代社会 · 战时稻田";
  $("cash").textContent = s.cash + (p < 5 ? " 贝壳" : " 铜钱");
  $("trail").innerHTML = phases.map((name,i) => '<span' + (i===p?' class="now" aria-current="step"':'') + '>' + name + '</span>').join("");
  $("weather").textContent = p >= 6 ? places[s.region].name + " · " + seasons[s.season] + "季 · " + temp() : p < 5 ? "火山脚下" : "古代 · 稻作试验田";
  let cards = "", body = "";
  if (p === 0) {
    cards = plot("🐚","浅滩","每次做工拾取 1 枚贝壳") + plot("🌰","未知种子",s.cash >= 2 ? "已拾到" : "在浅滩寻找");
    body = '<p>拾取 3 枚贝壳，换种植工具。第二次拾取时会找到一枚种子。</p>' +
      button("work","拾贝壳 · 空格",true,true) + button("tools","花 3 贝壳换工具",s.cash>=3);
  } else if (p === 1) {
    cards = plot(s.at ? "🌱" : "🌰","第一块田",s.at ? "已播种" : "等待播种");
    body = s.at ? cropTimer() + button("harvest","收获第一株作物",Date.now()>=s.at,true)
      : '<p>把未知种子播下去，等待它成熟。</p>' + button("sow","播下种子",true,true);
  } else if (p === 2) {
    cards = plot("🌾","第一次收成","你已经完成基础种植");
    body = '<p>第一批作物已交换成贝壳。现在可以换取属性工具，辨认这株作物并查看它的数值。</p>' +
      button("scan","花 2 贝壳解锁属性工具",s.cash>=2,true);
  } else if (p === 3) {
    cards = s.layout ? plot("🌾🌾","相邻试验格","山地稻 × 河边稻 · 第 3 天开花")
      : plot("🌾","亲本甲","山地稻 · 第 3 天开花") + plot("🌾","亲本乙","河边稻 · 第 3 天开花");
    const steps = ["去雄", "隔离套袋", "人工授粉", "复套袋"];
    body = '<p class="stats">山地稻 · 产量 2 / 耐旱 4　　河边稻 · 产量 4 / 耐旱 2</p>' +
      '<p>人工授粉教学。两株花期一致，调整位置后，把键盘劳动切到授粉。</p>' +
      '<div class="actions">' + button("move",s.layout?"恢复原位":"调整到相邻试验格",s.job===0) +
      button("switch",s.mode==="pollinate"?"切回拾贝壳":"切换到人工授粉",s.layout) + '</div>' +
      (s.job<4 ? button("work",s.mode==="pollinate" ? steps[s.job]+" · 空格" : "拾贝壳 · 空格",true,true)
        : button("sample","收取标记亲本的试验种",true,true)) + '<p class="hint">完成 ' + s.job + ' / 4 步</p>';
  } else if (p === 4) {
    cards = plot("🌋","火山","献祭换取泥土或修复零件") + plot("🌾","试验种","亲本甲 × 亲本乙");
    body = '<p>聚落仍缺粮。日志留下“批量增产”任务，等待未来的制种方法。</p><div class="actions">' +
      button("work","拾贝壳 · 空格") + button("mud","献祭 1 贝壳换火山泥",s.cash>=1&&!s.mud) +
      button("jump","献祭 3 贝壳，修复并穿越",s.cash>=3,true) + '</div>';
  } else if (p === 5) {
    const f = fathers[s.father];
    cards = plot("🌾","杂交制种田","不育系与恢复系分行相间") + plot("🌾","母本繁种田","不育系与保持系分行相间") +
      plot("🌱","种仓","母本 " + s.a + " 批 · 杂交种 " + s.f1 + " 袋");
    body = '<p>保持系帮助不育系留种。恢复系帮助生产可播种的杂交种。两块田都从不育系行收种。</p>' +
      '<label for="father">选择恢复系 </label>' + select("father",fathers,s.father) +
      '<p class="stats">每批预计 ' + f.seeds + ' 袋杂交种 · 子代 ' + f.maturity + ' 秒成熟（试玩节奏）</p>' +
      '<div class="actions">' + button("maintain","收取母本种") + button("three","用 1 批母本制杂交种",s.a>0,true) +
      button("work","替田主做工 · 空格") + button("two","花 3 铜钱解锁两系试验",s.cash>=3&&(s.f1>0||s.sold)) + '</div>' +
      '<p id="ancient-crop-status" class="hint"></p><div class="actions">' +
      button("plantHybrid","播种「"+fathers[s.lots?.[0] || s.father].name+"」杂交种",s.f1>0&&!s.ancientCrop) +
      button("sellHybrid","收割并卖粮",ancientCropReady()) + '</div>';
  } else if (p === 6) {
    const upcoming = places[s.region].weather[(s.season+1)%4];
    cards = Object.values(places).map(v => plot("🏞️",v.name,v.weather.map((w,i)=>seasons[i]+" "+w).join(" · "))).join("");
    cards += plot("🌱","种仓","光温敏母本 " + s.light + " 批 · 两系杂交种 " + s.twoSeeds + " 袋");
    body = '<p>这份母本在凉季可自交繁种，在暖季可与父本制杂交种。换地点或等待季节变化都能改变条件。</p>' +
      '<label for="region">试验地 </label>' + select("region",places,s.region) +
      '<p class="stats">当前可做：' + (fieldUsed() ? "本季已收种" : {凉:"繁殖母本",暖:"杂交制种",休耕:"休耕"}[temp()]) +
      ' · 下一季：' + seasons[(s.season+1)%4] + ' / ' + upcoming + '</p>' +
      '<div class="actions">' + button("season","快进到下一季") +
      button("increase","繁殖母本",temp()==="凉"&&!fieldUsed()) + button("cross","用 1 批母本制杂交种",temp()==="暖"&&s.light>0&&!fieldUsed(),true) +
      button("finish","提交种子，换穿越零件",s.twoSeeds>0) + '</div>';
  } else {
    cards = plot("🌾","种子已交付","产量任务已找到可规模复制的方案") + plot("🧰","穿越器","零件已装好");
    body = '<p>你完成了从第一次播种到两系制种的试玩。可以重开，试另一份恢复系或换一种季节安排。</p>';
  }
  $("plots").innerHTML = cards;
  $("task").innerHTML = "<h2>"+phases[p]+"</h2>"+body;
  $("log").innerHTML = s.logs.map(x=>"<li>"+x+"</li>").join("");
  timer();
}
function timer() {
  const crop = $("ancient-crop-status");
  if (crop) {
    const remaining = s.ancientCrop ? Math.max(0, Math.ceil((s.ancientCrop.readyAt-Date.now())/1000)) : 0;
    crop.textContent = s.ancientCrop ? (remaining ? "生产田 · 剩余 "+remaining+" 秒" : "生产田 · 可卖粮换 4 铜钱") : "生产田 · 等待播种";
    document.querySelector('[data-act="sellHybrid"]').disabled = !ancientCropReady();
  }
  const el = $("timer");
  if (!el) return;
  const remaining = Math.max(0, (s.at-Date.now())/1000);
  el.textContent = remaining ? "距离成熟约 " + Math.ceil(remaining) + " 秒" : "成熟了，可以收获。";
  $("growth").value = 8-remaining;
  document.querySelector('[data-act="harvest"]').disabled = remaining > 0;
}
function useField() { (s.used ||= {})[s.region] = s.cycle || 0; }
function act(name) {
  const p = s.phase;
  if (name === "work") {
    const now = Date.now();
    if (now-lastWork < 140) return;
    lastWork = now;
    if (p===3 && s.mode==="pollinate" && s.job<4) s.job++;
    else if ([0,3,4,5].includes(p) && !(p===3&&s.job===4)) s.cash++;
  }
  if (name==="tools"&&p===0&&s.cash>=3) { s.cash-=3; s.phase++; record("换到种植工具。"); }
  if (name==="sow"&&p===1&&!s.at) s.at=Date.now()+8000;
  if (name==="harvest"&&p===1&&s.at&&Date.now()>=s.at) { s.cash+=3; s.phase++; record("收获并交换了第一株作物，获得 3 贝壳。"); }
  if (name==="scan"&&p===2&&s.cash>=2) { s.cash-=2; s.phase++; record("已解锁属性工具，识别出水稻。"); }
  if (name==="move"&&p===3&&!s.job) { s.layout=!s.layout; if(!s.layout) s.mode="gather"; }
  if (name==="switch"&&p===3&&s.layout) s.mode=s.mode==="pollinate"?"gather":"pollinate";
  if (name==="sample"&&p===3&&s.job===4) { s.phase++; record("第一袋杂交种已标记。聚落仍需要能铺满大片田地的种子。"); }
  if (name==="mud"&&p===4&&s.cash>=1&&!s.mud) { s.cash--; s.mud=true; record("获得火山泥，古代试验田首次制种时可额外收 1 袋种。"); }
  if (name==="jump"&&p===4&&s.cash>=3) { s.cash=Math.floor((s.cash-3)/2); s.phase++; record("进入古代。剩余贝壳按 2:1 兑换铜钱。"); }
  if (name==="maintain"&&p===5) { s.a++; record("从不育系行收取一批母本种。"); }
  if (name==="three"&&p===5&&s.a>0) { const f=fathers[s.father]; s.a--; s.f1+=f.seeds; const lots=(s.lots ||= []); for(let i=0;i<f.seeds;i++) lots.push(s.father); if(s.mud) {s.mud=false; s.f1++; lots.push(s.father); record("施入火山泥，本批额外收获 1 袋种。");} else record("采用"+f.name+"，收获 "+f.seeds+" 袋杂交种。"); }
  if (name==="plantHybrid"&&p===5&&s.f1>0&&!s.ancientCrop) {
    const variety=s.lots?.shift() || s.father;
    s.f1--;
    s.ancientCrop={readyAt:Date.now()+fathers[variety].maturity*1000};
    record("播下"+fathers[variety].name+"的杂交种。");
  }
  if (name==="sellHybrid"&&p===5&&ancientCropReady()) {
    s.ancientCrop=null; s.cash+=4; s.sold=true;
    record("出售生产田的粮食，获得 4 铜钱。");
  }
  if (name==="two"&&p===5&&s.cash>=3&&(s.f1>0||s.sold)) { s.cash-=3; s.phase++; s.light=1; s.twoSeeds=0; record("拿到光温敏母本。查看两地的季节，再安排制种。"); }
  if (name==="season"&&p===6) { s.season=(s.season+1)%4; s.cycle=(s.cycle||0)+1; record("试验时间推进到"+seasons[s.season]+"季。"); }
  if (name==="increase"&&p===6&&temp()==="凉"&&!fieldUsed()) { useField(); s.light+=2; record("母本在凉季繁殖，种仓增加 2 批母本。"); }
  if (name==="cross"&&p===6&&temp()==="暖"&&s.light>0&&!fieldUsed()) { useField(); s.light--; s.twoSeeds+=4; record("收获 4 袋两系杂交种。"); }
  if (name==="finish"&&p===6&&s.twoSeeds>0) { s.phase++; record("村民收下杂交种，交给你穿越零件。"); }
  save();
  render();
}
$("task").addEventListener("click",e=>{const b=e.target.closest("button[data-act]"); if(b) act(b.dataset.act);});
$("task").addEventListener("change",e=>{
  if(e.target.id==="father"&&Object.hasOwn(fathers,e.target.value)) s.father=e.target.value;
  if(e.target.id==="region"&&Object.hasOwn(places,e.target.value)) s.region=e.target.value;
  save(); render(); $(e.target.id)?.focus();
});
window.addEventListener("keydown",e=>{
  if(e.code==="Space" && !e.target.closest("button, select, input")) { e.preventDefault(); if(!e.repeat) act("work"); }
});
$("compact").onclick=()=>{const on=document.body.classList.toggle("tight"); $("compact").textContent=on?"展开模式":"紧凑模式";};
$("reset").onclick=()=>{if(confirm("清除当前进度并从头试玩？")) {s=fresh(); if (window.farmDesktop) $("background").checked=false; save(); render();}};
setInterval(timer,250);
render();



if (window.farmDesktop) {
  $("desktop-tools").hidden = false;
  $("background").checked = Boolean(s.background);
  $("background").addEventListener("change", () => {
    s.background = $("background").checked;
    save();
  });
  $("pin").addEventListener("click", async () => {
    const pinned = await window.farmDesktop.togglePin();
    $("pin").setAttribute("aria-pressed", String(pinned));
    $("pin").textContent = pinned ? "取消置顶" : "窗口置顶";
  });
  setInterval(async () => {
    if (!s.background || document.hasFocus() || ![0,3,4,5].includes(s.phase)) return;
    const idle = await window.farmDesktop.idleSeconds();
    if (s.background && !document.hasFocus() && idle < 4 && [0,3,4,5].includes(s.phase)) act("work");
  }, 4000);
}
