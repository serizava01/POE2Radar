namespace POE2Radar.Overlay.Web;

/// <summary>
/// Self-contained modern DevTools web dashboard served at <c>GET /</c> by <see cref="ApiServer"/>.
/// Uses same-origin relative endpoints (<c>/state</c>, <c>/api/settings</c>, <c>/api/display-rules</c>,
/// <c>/api/nav</c>, <c>/api/landmarks</c>, <c>/api/atlas</c>, etc.) so all reads and writes sync natively.
/// </summary>
internal static class DashboardHtml
{
    public const string Page = """
<!DOCTYPE html>
<html lang="th">
<head>
<meta charset="utf-8" />
<meta name="viewport" content="width=device-width, initial-scale=1" />
<title>POE2Radar — DevTools Dashboard</title>
<style>
  :root{
    --bg:#111113; --bg2:#151619; --rail:#0d0d0f; --panel:#18191d; --panel2:#1f2026;
    --line:#27282e; --line-soft:#202126;
    --ink:#eceef2; --ink-dim:#9aa0ad; --ink-faint:#656b78;
    --accent:#2fd38c; --accent-dim:rgba(47,211,140,.14); --accent-border:rgba(47,211,140,.42);
    --amber:#e5b546; --blue:#54a3ff; --purple:#b388ff; --danger:#f26464;
    --rare:#f1e36b; --magic:#7f93ff; --unique:#e57c38; --normal:#d2d6de;
    --shadow:0 14px 34px -16px rgba(0,0,0,.85);
  }
  *{box-sizing:border-box}
  html,body{height:100%}
  body{
    margin:0; background:var(--bg); color:var(--ink);
    font-family:-apple-system,BlinkMacSystemFont,"Segoe UI",Roboto,"Noto Sans Thai",sans-serif;
    font-size:13px; line-height:1.45; -webkit-font-smoothing:antialiased; overflow:hidden;
  }
  code,.mono{font-family:"Cascadia Code","Consolas",ui-monospace,monospace}

  /* ── Layout Shell: Left Icon Rail + Main Workspace ── */
  .app{display:grid; grid-template-columns:54px 1fr; height:100vh}
  .app.expanded{grid-template-columns:196px 1fr}

  .rail{
    background:var(--rail); border-right:1px solid var(--line);
    display:flex; flex-direction:column; padding:10px 7px; gap:4px; user-select:none;
  }
  .brand{
    display:flex; align-items:center; gap:10px; padding:7px 8px; margin-bottom:6px;
    border-radius:8px; color:var(--accent); font-weight:700; letter-spacing:.04em;
  }
  .brand svg{width:22px; height:22px; flex:none}
  .brand span{display:none; font-size:13px; color:var(--ink)}
  .app.expanded .brand span{display:inline}

  .navbtn{
    display:flex; align-items:center; gap:11px; width:100%; padding:9px 10px;
    border:1px solid transparent; border-radius:8px; background:transparent;
    color:var(--ink-dim); cursor:pointer; font-size:12.5px; text-align:left; transition:.15s;
  }
  .navbtn svg{width:18px; height:18px; flex:none; stroke:currentColor; fill:none; stroke-width:1.8}
  .navbtn:hover{background:rgba(255,255,255,.04); color:var(--ink)}
  .navbtn.on{background:var(--accent-dim); border-color:var(--accent-border); color:var(--accent); font-weight:600}
  .navbtn .lbl{display:none; white-space:nowrap; overflow:hidden; text-overflow:ellipsis}
  .app.expanded .navbtn .lbl{display:inline}
  .rail-gap{flex:1}

  .workspace{display:grid; grid-template-rows:48px 1fr; min-width:0; min-height:0}

  /* ── Top Header Bar ── */
  header{
    display:flex; align-items:center; gap:12px; padding:0 20px;
    border-bottom:1px solid var(--line); background:var(--bg2);
  }
  .page-title{display:flex; align-items:center; gap:9px; font-size:14px; font-weight:600; color:var(--ink)}
  .page-title svg{width:17px; height:17px; stroke:var(--accent); fill:none; stroke-width:1.9}
  .hgap{flex:1}
  .pill-stat{
    display:inline-flex; align-items:center; gap:7px; padding:4px 11px;
    background:var(--panel); border:1px solid var(--line); border-radius:999px;
    font-size:11.5px; color:var(--ink-dim);
  }
  .pill-stat b{color:var(--ink); font-weight:600}
  .dot{width:8px; height:8px; border-radius:50%; background:var(--danger)}
  .pill-stat.live .dot{background:var(--accent); box-shadow:0 0 0 3px var(--accent-dim)}
  .pill-stat.live{border-color:var(--accent-border); color:var(--ink)}

  .saved-badge{
    font-size:11px; color:var(--accent); background:var(--accent-dim);
    border:1px solid var(--accent-border); padding:3px 10px; border-radius:999px;
    opacity:0; transition:opacity .25s; pointer-events:none;
  }
  .saved-badge.show{opacity:1}

  /* ── Views & DevTools Cards ── */
  .view{overflow-y:auto; padding:20px 24px 36px; min-height:0}
  .view[hidden]{display:none}
  .grid-2{display:grid; grid-template-columns:repeat(auto-fit,minmax(390px,1fr)); gap:18px; align-items:start}
  .col-stack{display:flex; flex-direction:column; gap:16px; min-width:0}

  .sec-head{font-size:13px; font-weight:600; color:var(--ink); margin:0 0 8px; display:flex; align-items:center; justify-content:space-between}
  .sec-head small{font-weight:400; color:var(--ink-dim); font-size:11.5px}

  .group{
    background:var(--panel); border:1px solid var(--line); border-radius:10px;
    overflow:hidden; box-shadow:var(--shadow);
  }
  .row{
    display:flex; align-items:center; justify-content:space-between; gap:14px;
    padding:11px 15px; border-bottom:1px solid var(--line-soft);
  }
  .row:last-child{border-bottom:none}
  .row:hover{background:rgba(255,255,255,.015)}
  .rl{min-width:0; flex:1}
  .rl .t{font-size:13px; color:var(--ink); font-weight:500}
  .rl .d{font-size:11.5px; color:var(--ink-dim); margin-top:2px; line-height:1.4}

  /* ── Emerald Toggle Switch (DevTools style) ── */
  .sw{position:relative; width:40px; height:22px; flex:none; cursor:pointer; display:inline-block}
  .sw input{opacity:0; width:0; height:0; position:absolute}
  .sw .track{position:absolute; inset:0; background:#2a2c34; border:1px solid #373a45; border-radius:999px; transition:.18s}
  .sw .knob{position:absolute; top:3px; left:3px; width:14px; height:14px; border-radius:50%; background:#cfd4df; transition:.18s}
  .sw input:checked ~ .track{background:var(--accent); border-color:var(--accent)}
  .sw input:checked ~ .knob{transform:translateX(18px); background:#ffffff}

  /* ── Inputs, Selects & Buttons ── */
  .inp, select.inp{
    background:#111215; color:var(--ink); border:1px solid var(--line);
    border-radius:7px; padding:6px 10px; font-size:12.5px; font-family:inherit;
  }
  .inp:focus, select.inp:focus{outline:none; border-color:var(--accent)}
  .inp.num{width:88px; text-align:right}
  .inp.sz{width:62px; text-align:right}
  .inp.keyin{width:54px; text-align:center; text-transform:uppercase; font-weight:600}

  .btn{
    display:inline-flex; align-items:center; gap:6px; padding:6px 12px;
    background:var(--panel2); color:var(--ink); border:1px solid var(--line);
    border-radius:7px; font-size:12px; font-weight:500; cursor:pointer; transition:.15s;
  }
  .btn:hover{border-color:#3d404c; background:#252730}
  .btn.primary{background:var(--accent-dim); border-color:var(--accent-border); color:var(--accent); font-weight:600}
  .btn.primary:hover{background:rgba(47,211,140,.22)}
  .btn.danger{color:var(--danger); border-color:rgba(242,100,100,.3)}
  .btn.danger:hover{background:rgba(242,100,100,.12)}

  .chip{
    display:inline-flex; align-items:center; gap:5px; padding:4px 11px;
    border-radius:999px; font-size:11.5px; background:#141519; color:var(--ink-dim);
    border:1px solid var(--line); cursor:pointer; user-select:none; transition:.15s;
  }
  .chip:hover{border-color:#424654; color:var(--ink)}
  .chip.on{background:var(--accent-dim); border-color:var(--accent-border); color:var(--accent); font-weight:600}

  /* ── Vitals & Telemetry Bars ── */
  .vital-box{padding:12px 15px; border-bottom:1px solid var(--line-soft)}
  .vital-box:last-child{border-bottom:none}
  .vtop{display:flex; justify-content:space-between; font-size:12px; margin-bottom:6px; color:var(--ink-dim)}
  .vtop b{color:var(--ink)}
  .vbar{height:7px; background:#101114; border-radius:999px; overflow:hidden; border:1px solid var(--line)}
  .vbar i{display:block; height:100%; transition:width .3s ease}
  .vbar.hp i{background:linear-gradient(90deg,#c93b3b,#f26464)}
  .vbar.es i{background:linear-gradient(90deg,#1d9e8f,#38e8d0)}
  .vbar.mp i{background:linear-gradient(90deg,#3662cf,#6aa3ff)}

  .stat-grid{display:grid; grid-template-columns:repeat(4,1fr); gap:10px; margin-bottom:16px}
  .stat-card{background:var(--panel); border:1px solid var(--line); border-radius:10px; padding:12px 14px}
  .stat-card .n{font-size:21px; font-weight:700; color:var(--ink); line-height:1.1}
  .stat-card .l{font-size:11px; color:var(--ink-dim); margin-top:4px}

  /* ── Nav Targets List ── */
  .nav-item{
    display:flex; align-items:center; gap:10px; padding:9px 14px;
    border-bottom:1px solid var(--line-soft); cursor:pointer;
  }
  .nav-item:last-child{border-bottom:none}
  .nav-item:hover{background:rgba(255,255,255,.025)}
  .nav-item.sel{background:var(--accent-dim)}
  .nav-dot{width:10px; height:10px; border-radius:50%; border:1.5px solid var(--ink-faint); flex:none}
  .nav-item.sel .nav-dot{background:var(--accent); border-color:var(--accent)}
  .nav-title{flex:1; min-width:0; overflow:hidden; text-overflow:ellipsis; white-space:nowrap; font-size:12.5px}
  .nav-tag{font-size:10px; padding:2px 7px; border-radius:6px; background:#121316; border:1px solid var(--line); color:var(--ink-dim)}

  /* ── Tables (Entities / Atlas) ── */
  .tbl-wrap{background:var(--panel); border:1px solid var(--line); border-radius:10px; overflow:auto; max-height:540px}
  table{width:100%; border-collapse:collapse; font-size:12px}
  th{
    position:sticky; top:0; background:#15161a; color:var(--ink-dim); font-weight:600;
    text-align:left; padding:9px 12px; border-bottom:1px solid var(--line); font-size:11px;
  }
  td{padding:8px 12px; border-bottom:1px solid var(--line-soft); white-space:nowrap}
  tr:hover td{background:rgba(255,255,255,.02)}
  .rar-Normal{color:var(--normal)} .rar-Magic{color:var(--magic)} .rar-Rare{color:var(--rare)} .rar-Unique{color:var(--unique)}

  /* ── Display Rules & Icon Picker ── */
  .drrow{background:var(--panel); border:1px solid var(--line); border-radius:9px; margin-bottom:8px; overflow:hidden}
  .drhead{display:flex; align-items:center; gap:9px; padding:9px 12px; cursor:pointer}
  .drhead:hover{background:rgba(255,255,255,.02)}
  .drrow.off .drnm,.drrow.off .drsum{opacity:.45}
  .drnm{font-weight:600; color:var(--ink); max-width:210px; overflow:hidden; text-overflow:ellipsis; white-space:nowrap}
  .drsum{flex:1; min-width:0; color:var(--ink-dim); font-size:11.5px; overflow:hidden; text-overflow:ellipsis; white-space:nowrap}
  .drbody{padding:12px; border-top:1px solid var(--line-soft); background:#141519; display:flex; flex-direction:column; gap:9px}
  .flex-row{display:flex; align-items:center; gap:8px; flex-wrap:wrap}

  .iconpick{
    display:inline-flex; align-items:center; gap:6px; padding:4px 8px;
    background:#111215; border:1px solid var(--line); border-radius:6px; cursor:pointer;
  }
  .iconpick .ipreview{width:15px; height:15px; display:inline-flex}
  .iconpick .ipreview svg{width:15px; height:15px}
  #iconPop{
    position:fixed; z-index:1200; display:none; background:var(--panel2);
    border:1px solid var(--accent-border); border-radius:8px; padding:8px;
    box-shadow:var(--shadow); max-height:280px; overflow:auto;
  }
  #iconPop.open{display:block}
  .ipop-grid{display:grid; grid-template-columns:repeat(6,40px); gap:4px}
  .ipop-cell{display:flex; flex-direction:column; align-items:center; justify-content:center; height:40px; border-radius:5px; cursor:pointer; gap:2px}
  .ipop-cell:hover{background:rgba(255,255,255,.07)}
  .ipop-cell svg{width:18px; height:18px}
  .ipop-cell span{font-size:8px; color:var(--ink-dim); max-width:36px; overflow:hidden; text-overflow:ellipsis; white-space:nowrap}

  /* ── Modal Picker ── */
  #pickPop{position:fixed; inset:0; z-index:1100; display:none; background:rgba(0,0,0,.65); padding:6vh 4vw}
  #pickPop.open{display:flex; justify-content:center; align-items:flex-start}
  .pickbox{width:min(760px,100%); max-height:86vh; background:var(--panel); border:1px solid var(--line); border-radius:10px; display:flex; flex-direction:column; overflow:hidden; box-shadow:var(--shadow)}
  .pickhead{display:flex; gap:8px; padding:12px; border-bottom:1px solid var(--line)}
  .picklist{overflow:auto; max-height:64vh}
  .pickrow{display:flex; align-items:center; gap:10px; padding:8px 14px; border-bottom:1px solid var(--line-soft); cursor:pointer}
  .pickrow:hover{background:rgba(255,255,255,.03)}

  /* ── HP Grid ── */
  .hpgrid{display:grid; grid-template-columns:36px 76px 1fr 42px 76px; gap:8px 10px; align-items:center; padding:12px 15px}
  .hpgrid .hph{font-size:11px; color:var(--ink-dim); font-weight:600}
  input[type=color]{width:32px; height:26px; padding:0; border:1px solid var(--line); border-radius:6px; background:transparent; cursor:pointer}
  input[type=range]{accent-color:var(--accent)}

  ::-webkit-scrollbar{width:8px; height:8px}
  ::-webkit-scrollbar-thumb{background:#2d3039; border-radius:4px}

  /* ── Expedition planner view (ported from upstream v0.20.x, restyled for this dashboard) ── */
  [data-view="expedition"] .panel-grid{display:grid; grid-template-columns:repeat(auto-fill,minmax(330px,1fr)); gap:16px; align-items:start}
  [data-view="expedition"] .card{border:1px solid var(--line); border-radius:10px; background:var(--panel); padding:14px 18px}
  [data-view="expedition"] .card h3{font-size:13px; margin:0 0 10px; font-weight:600; color:var(--ink)}
  [data-view="expedition"] .tag{color:var(--ink-faint); font-size:10.5px; font-weight:400}
  [data-view="expedition"] .row{display:flex; align-items:center; justify-content:space-between; gap:14px; padding:7px 0; border-top:1px solid var(--line-soft)}
  [data-view="expedition"] .row:first-of-type{border-top:0}
  [data-view="expedition"] .rl{font-size:12.5px; color:var(--ink)}
  [data-view="expedition"] .rl small{display:block; color:var(--ink-faint); font-size:11px; margin-top:2px}
  [data-view="expedition"] .hint-row{color:var(--ink-faint)!important; font-size:11px!important; font-style:italic}
  [data-view="expedition"] .numin{font:inherit; font-size:12px; color:var(--ink); background:#0c0d10; border:1px solid var(--line); border-radius:6px; padding:5px 8px; width:84px; text-align:right}
  [data-view="expedition"] .trow-ctl{display:flex; align-items:center; gap:9px; flex:none}
  [data-view="expedition"] .i-color{width:30px; height:24px; padding:0; border:1px solid var(--line); border-radius:4px; background:transparent; cursor:pointer}
  [data-view="expedition"] .controls{display:flex; flex-wrap:wrap; gap:8px; align-items:center}
  [data-view="expedition"] .addbtn{font:inherit; font-size:12px; font-weight:600; color:var(--accent); background:var(--accent-dim); border:1px solid var(--accent-border); border-radius:8px; cursor:pointer}
  [data-view="expedition"] .addbtn:disabled{opacity:.45; cursor:not-allowed}
  [data-view="expedition"] .saved{font-size:11px; color:var(--accent); opacity:0; transition:opacity .3s}
  [data-view="expedition"] .saved.show{opacity:1}
</style>
</head>
<body>
<div class="app" id="appShell">
  <!-- Left DevTools Rail -->
  <aside class="rail">
    <div class="brand" title="POE2Radar DevTools">
      <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><polygon points="12 2 22 20 12 16 2 20 12 2"/></svg>
      <span>POE2RADAR</span>
    </div>

    <button class="navbtn on" data-tab="overview" title="Overview &amp; Navigation">
      <svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="9"/><line x1="12" y1="8" x2="12" y2="12"/><circle cx="12" cy="16" r="1"/></svg>
      <span class="lbl">ภาพรวม (Overview)</span>
    </button>
    <button class="navbtn" data-tab="filters" title="Display Rules &amp; Hidden">
      <svg viewBox="0 0 24 24"><polygon points="22 3 2 3 10 12.46 10 19 14 21 14 12.46 22 3"/></svg>
      <span class="lbl">กฎการแสดงผล (Rules)</span>
    </button>
    <button class="navbtn" data-tab="entities" title="Live Entities &amp; Landmarks">
      <svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="3"/><path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 0 1-4 0v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 0 1 0-4h.09A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06a1.65 1.65 0 0 0 1.82.33H9a1.65 1.65 0 0 0 1-1.51V3a2 2 0 0 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82V9c.26.604.852.997 1.51 1H21a2 2 0 0 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1z"/></svg>
      <span class="lbl">เรดาร์สด (Entities)</span>
    </button>
    <button class="navbtn" data-tab="landmarks" title="Curated Landmarks">
      <svg viewBox="0 0 24 24"><path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0 1 18 0z"/><circle cx="12" cy="10" r="3"/></svg>
      <span class="lbl">แลนด์มาร์ก (Landmarks)</span>
    </button>
    <button class="navbtn" data-tab="atlas" title="Endgame Atlas">
      <svg viewBox="0 0 24 24"><polygon points="1 6 1 22 8 18 16 22 23 18 23 2 16 6 8 2 1 6"/><line x1="8" y1="2" x2="8" y2="18"/><line x1="16" y1="6" x2="16" y2="22"/></svg>
      <span class="lbl">แผนที่ (Atlas)</span>
    </button>
    <button class="navbtn" data-tab="expedition" title="Expedition Explosive Planner">
      <svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="9"/><circle cx="12" cy="12" r="3"/><line x1="12" y1="1" x2="12" y2="5"/><line x1="12" y1="19" x2="12" y2="23"/><line x1="1" y1="12" x2="5" y2="12"/><line x1="19" y1="12" x2="23" y2="12"/></svg>
      <span class="lbl">เอ็กซ์พีดิชัน (Expedition)</span>
    </button>
    <button class="navbtn" data-tab="value" title="Pricing &amp; Economy">
      <svg viewBox="0 0 24 24"><line x1="12" y1="1" x2="12" y2="23"/><path d="M17 5H9.5a3.5 3.5 0 0 0 0 7h5a3.5 3.5 0 0 1 0 7H6"/></svg>
      <span class="lbl">ราคาไอเทม (Item Value)</span>
    </button>

    <div class="rail-gap"></div>

    <button class="navbtn" data-tab="settings" title="DevTools Settings">
      <svg viewBox="0 0 24 24"><line x1="4" y1="21" x2="4" y2="14"/><line x1="4" y1="10" x2="4" y2="3"/><line x1="12" y1="21" x2="12" y2="12"/><line x1="12" y1="8" x2="12" y2="3"/><line x1="20" y1="21" x2="20" y2="16"/><line x1="20" y1="12" x2="20" y2="3"/><line x1="1" y1="14" x2="7" y2="14"/><line x1="9" y1="8" x2="15" y2="8"/><line x1="17" y1="16" x2="23" y2="16"/></svg>
      <span class="lbl">ตั้งค่า (Settings)</span>
    </button>
  </aside>

  <!-- Main Workspace -->
  <div class="workspace">
    <header>
      <div class="page-title" id="pageTitle">
        <svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="9"/><line x1="12" y1="8" x2="12" y2="12"/><circle cx="12" cy="16" r="1"/></svg>
        <span id="pageTitleTxt">ภาพรวมและเส้นทางนำทาง (Overview)</span>
      </div>
      <div class="hgap"></div>
      <span class="saved-badge" id="savedBadge">&#10003; บันทึกลง config แล้ว</span>
      <!-- Auto-Flask Toggle -->
      <label class="pill-stat" style="cursor:pointer;gap:8px" title="เปิด/ปิด Auto-Flask (F8)">
        <span style="font-size:11.5px">Auto-Flask</span>
        <span class="sw" style="width:34px;height:18px">
          <input type="checkbox" id="autoFlaskToggle" data-set="autoFlaskEnabled">
          <span class="track"></span>
          <span class="knob" style="width:12px;height:12px;top:2px;left:2px"></span>
        </span>
      </label>
      <div class="pill-stat" id="areaChip">โซน: <b>—</b></div>
      <div class="pill-stat" id="connPill"><span class="dot"></span><span id="connTxt">กำลังเชื่อมต่อ...</span></div>
    </header>

    <!-- TAB 1: OVERVIEW & NAVIGATION -->
    <section class="view" data-view="overview">
      <div class="stat-grid">
        <div class="stat-card"><div class="n" id="cEnt">0</div><div class="l">เอนทิตีทั้งหมด (Entities)</div></div>
        <div class="stat-card"><div class="n" style="color:var(--accent)" id="cPoi">0</div><div class="l">จุดสำคัญ (POI)</div></div>
        <div class="stat-card"><div class="n" style="color:var(--danger)" id="cMon">0</div><div class="l">มอนสเตอร์ (Monsters)</div></div>
        <div class="stat-card"><div class="n" style="color:var(--amber)" id="cLm">0</div><div class="l">แลนด์มาร์ก (Landmarks)</div></div>
      </div>

      <div class="grid-2">
        <div class="col-stack">
          <div>
            <div class="sec-head">สถานะตัวละคร (Vitals &amp; Telemetry) <small id="perfTxt">—</small></div>
            <div class="group">
              <div class="vital-box">
                <div class="vtop"><span>พลังชีวิต (Life)</span><b id="hpNum">0%</b></div>
                <div class="vbar hp"><i id="hpBar" style="width:0%"></i></div>
              </div>
              <div class="vital-box" id="esBox">
                <div class="vtop"><span>เกราะพลังงาน (Energy Shield)</span><b id="esNum">0%</b></div>
                <div class="vbar es"><i id="esBar" style="width:0%"></i></div>
              </div>
              <div class="vital-box">
                <div class="vtop"><span>มานา (Mana)</span><b id="mpNum">0%</b></div>
                <div class="vbar mp"><i id="mpBar" style="width:0%"></i></div>
              </div>
              <div class="row"><div class="rl"><div class="t">โซนปัจจุบัน (Area)</div></div><span class="mono" id="kAreaName">—</span></div>
              <div class="row"><div class="rl"><div class="t">รหัสโซน / เลเวล</div></div><span class="mono" id="kAlvl">—</span></div>
              <div class="row"><div class="rl"><div class="t">สถานะ Auto-Flask (F8)</div></div><span class="mono" id="kFlask">—</span></div>
            </div>
          </div>

          <div id="zoneNotesCard" hidden>
            <div class="sec-head">บันทึกช่วยเล่นประจำโซน (Zone Guide)</div>
            <div class="group">
              <div class="row"><div class="rl"><div class="t" id="zNoteTitle">—</div><div class="d" id="zNoteBody" style="white-space:pre-wrap;margin-top:6px"></div></div></div>
            </div>
          </div>

          <div id="monoCard" hidden>
            <div class="sec-head">รางวัลเสาหิน (Monolith Rewards)</div>
            <div class="group" id="monoList"></div>
          </div>
        </div>

        <div class="col-stack">
          <div>
            <div class="sec-head">
              <span>เป้าหมายนำทาง A* (Navigation Targets)</span>
              <button class="btn danger" id="navClearBtn">ล้างเส้นทางทั้งหมด (F7)</button>
            </div>
            <div class="group" id="navList">
              <div class="row"><div class="rl"><div class="d">กำลังโหลดเป้าหมายนำทาง...</div></div></div>
            </div>
          </div>
        </div>
      </div>
    </section>

    <!-- TAB 2: RULES & HIDDEN -->
    <section class="view" data-view="filters" hidden>
      <div class="col-stack">
        <div>
          <div class="sec-head">
            <span>Display Rules (กฎแสดงไอคอนและลากเส้นอัตโนมัติ — เรียงลำดับบนลงล่าง)</span>
            <div class="flex-row">
              <button class="btn primary" id="drPick">+ เลือกจากข้อมูลในแมพ...</button>
              <button class="btn" id="drAdd">+ สร้างกฎเปล่า</button>
            </div>
          </div>
          <div id="drList"></div>
        </div>

        <div>
          <div class="sec-head"><span>Hidden Patterns (ซ่อนเอนทิตีทิ้งถาวรจากเรดาร์และลิสต์)</span></div>
          <div class="group">
            <div class="row"><div class="rl"><div class="d">เอนทิตีที่ตรงกับคำหรือ glob (<code>*</code> / <code>?</code>) จะถูกตัดออกทันทีก่อนประมวลผลกฎอื่น</div></div></div>
            <div class="row"><div id="hideList" class="flex-row"></div></div>
            <div class="row">
              <input class="inp" id="hidePattern" style="flex:1" placeholder="พิมพ์คำค้นหรือ glob เช่น AbyssCrack, *Daemon*">
              <button class="btn primary" id="hideAdd">+ ซ่อนรายการ</button>
            </div>
          </div>
        </div>
      </div>
    </section>

    <!-- TAB 3: LIVE ENTITIES -->
    <section class="view" data-view="entities" hidden>
      <div class="flex-row" style="margin-bottom:12px">
        <button class="chip on" data-ecat="">ทั้งหมด</button>
        <button class="chip" data-ecat="Monster">Monster</button>
        <button class="chip" data-ecat="Chest">Chest</button>
        <button class="chip" data-ecat="Transition">Transition</button>
        <button class="chip" data-ecat="Npc">NPC</button>
        <button class="chip" data-ecat="Other">Other</button>
        <button class="chip" data-ecat="__poi" title="เอนทิตีที่มี MinimapIcon = ธง/ไอคอนบนมินิแมป (บอส, จุดสำคัญ)">&#9873; POI (ไอคอนมินิแมป)</button>
        <button class="chip" data-ecat="__elite" title="Rarity = Rare หรือ Unique (ชื่อสีทอง/ส้ม)">อีลิท (Rare/Unique)</button>
        <input class="inp" id="entSearch" style="flex:1;min-width:200px" placeholder="ค้นหาชื่อ, metadata, หรือกดคลิกแถวเพื่อปักหมุดนำทาง...">
        <button class="btn" id="entRefreshBtn">&#8635; รีเฟรช</button>
      </div>
      <div class="tbl-wrap">
        <table>
          <thead><tr><th>นำทาง</th><th>หมวด</th><th>ชื่อ / Metadata</th><th>ระดับ</th><th>มินิแมป</th><th>ระยะ</th><th>พิกัด</th></tr></thead>
          <tbody id="entTbody"></tbody>
        </table>
      </div>
    </section>

    <!-- TAB 4: LANDMARKS -->
    <section class="view" data-view="landmarks" hidden>
      <div class="col-stack">
        <div class="sec-head">
          <span>Curated Landmarks (ป้ายชื่อจุดสำคัญประจำแมพ)</span>
          <div class="flex-row">
            <button class="chip on" id="lmAreaOnly">เฉพาะโซนนี้</button>
            <button class="btn" id="lmImport">Import JSON</button>
            <button class="btn" id="lmExport">Export JSON</button>
          </div>
        </div>
        <div class="group">
          <div class="row">
            <input class="inp" id="lmSearch" style="flex:1" placeholder="กรองตามโซน / tile path / ชื่อป้าย...">
          </div>
          <div id="lmList"></div>
          <div class="row">
            <input class="inp mono" id="lmArea" placeholder="โซน (เช่น P2_3 หรือ *)" style="width:140px">
            <input class="inp mono" id="lmPat" placeholder="tile path / pattern" style="flex:1">
            <input class="inp" id="lmLabel" placeholder="ชื่อที่แสดง" style="width:180px">
            <button class="btn primary" id="lmAdd">+ เพิ่มป้าย</button>
          </div>
        </div>
      </div>
    </section>

    <!-- TAB 5: ATLAS -->
    <section class="view" data-view="atlas" hidden>
      <div class="col-stack">
        <div class="sec-head">
          <span>Atlas Highlights &amp; Routes <small id="atlasStatus">—</small></span>
          <div class="flex-row">
            <button class="btn primary" id="atlasRefresh">&#8635; อ่านข้อมูล Atlas</button>
          </div>
        </div>
        <div class="group">
          <div class="row">
            <div class="flex-row" id="atlasPresets">
              <span style="color:var(--ink-dim);font-size:12px">ชุดด่วน:</span>
              <button class="chip" data-preset="castles">Castles</button>
              <button class="chip" data-preset="citadels">&#9733; Citadels</button>
              <button class="chip" data-preset="deadly">&#9760; Deadly Boss</button>
              <button class="chip" data-preset="bosses">Bosses</button>
              <button class="chip" data-preset="towers">Towers</button>
              <button class="chip" data-preset="uniques">Uniques</button>
            </div>
          </div>
          <div class="row" id="atlasOpts">
            <div class="flex-row" style="gap:16px">
              <label class="flex-row"><input type="checkbox" data-atset="atlasHideCompleted"> ซ่อนด่านที่ผ่านแล้ว</label>
              <label class="flex-row"><input type="checkbox" data-atset="atlasHideAccessible"> ซ่อนด่านที่เข้าได้ทันที</label>
              <label class="flex-row"><input type="checkbox" data-atset="atlasShowContentIcons"> แสดงไอคอนคอนเทนต์</label>
              <label class="flex-row">ขนาดไอคอน <input class="inp sz" type="number" data-atset="atlasContentIconSize" min="12" max="64"></label>
              <label class="flex-row">ระยะลูกศรเส้นทาง <input class="inp sz" type="number" data-atset="atlasRouteArrowSpacing" min="1.5" max="18" step="0.5"></label>
            </div>
          </div>
          <div class="row"><div id="atlasActive" class="flex-row"></div></div>
          <div class="row">
            <div class="flex-row" style="flex:1">
              <button class="chip on" data-group="all">ทั้งหมด</button>
              <button class="chip" data-group="Kind">Kind</button>
              <button class="chip" data-group="Type">Type</button>
              <button class="chip" data-group="Content">Content</button>
              <button class="chip" data-group="Map">Map</button>
              <button class="chip" id="atlasHlSelOnly">เฉพาะที่เปิดใช้</button>
              <button class="btn danger" id="atlasHlClear">ล้างทั้งหมด</button>
              <input class="inp" id="atlasHlFilter" style="margin-left:auto;width:190px" placeholder="ค้นหาชื่อแมพ/บอส...">
            </div>
          </div>
          <div id="atlasHlTable" style="max-height:420px;overflow:auto"></div>
        </div>

        <div class="sec-head">
          <span>Map Colour Groups (จัดกลุ่มสีวงแหวนบน Atlas)</span>
          <button class="btn" id="atlasGroupAdd">+ เพิ่มกลุ่มสี</button>
        </div>
        <div class="group" id="atlasGroups"></div>
      </div>
    </section>

    <!-- TAB 6: ITEM VALUE -->
    <section class="view" data-view="value" hidden>
      <div class="grid-2">
        <div class="col-stack">
          <div>
            <div class="sec-head">ราคาตลาดกลาง (poe.ninja) <small id="priceStatus">—</small></div>
            <div class="group">
              <div class="row"><div class="rl"><div class="t">ลีกที่ใช้ดึงราคา (League)</div><div class="d">เว้นว่างไว้เพื่อให้ตรวจจับลีกจากตัวเกมอัตโนมัติ</div></div>
                <input class="inp" id="giLeague" data-gi="league" placeholder="auto-detect" style="width:170px"></div>
              <div class="row"><div class="rl"><div class="t">เตือนรายการขายน้อย (Low-listing)</div><div class="d">ติดเครื่องหมาย ? ถ้ารายการขายในตลาดน้อยกว่า N ชิ้น</div></div>
                <input class="inp num" type="number" min="0" data-gi="minQuantity"></div>
            </div>
          </div>

          <div>
            <div class="sec-head">ป้ายราคาไอเทมตกพื้น (Ground Loot)</div>
            <div class="group">
              <div class="row"><div class="rl"><div class="t">แสดงมูลค่าไอเทมบนพื้น</div><div class="d">วาดป้ายราคา Exalted ทับบนไอเทมที่ดรอป</div></div>
                <label class="sw"><input type="checkbox" data-gi="enabled"><span class="track"></span><span class="knob"></span></label></div>
              <div class="row"><div id="giCats" class="flex-row">
                <span class="chip" data-gicat="Uniques">Uniques</span>
                <span class="chip" data-gicat="Currency">Currency</span>
                <span class="chip" data-gicat="Runes">Runes</span>
                <span class="chip" data-gicat="SoulCores">Soul Cores</span>
                <span class="chip" data-gicat="UncutGems">Uncut Gems</span>
                <span class="chip" data-gicat="Essences">Essences</span>
                <span class="chip" data-gicat="Fragments">Fragments</span>
                <span class="chip" data-gicat="Tablets">Tablets</span>
                <span class="chip" data-gicat="Delirium">Delirium</span>
                <span class="chip" data-gicat="Idols">Idols</span>
                <span class="chip" data-gicat="Abyss">Abyss</span>
                <span class="chip" data-gicat="Ritual">Ritual</span>
                <span class="chip" data-gicat="Breach">Breach</span>
                <span class="chip" data-gicat="Expedition">Expedition</span>
              </div></div>
              <div class="row"><div class="rl"><div class="t">ขั้นต่ำ Uniques (Ex)</div></div><input class="inp num" type="number" step="0.1" min="0" data-gi="uniqueMinEx"></div>
              <div class="row"><div class="rl"><div class="t">ขั้นต่ำ Currency (Ex)</div></div><input class="inp num" type="number" step="0.1" min="0" data-gi="currencyMinEx"></div>
              <div class="row"><div class="rl"><div class="t">ขั้นต่ำหมวดอื่นๆ (Ex)</div></div><input class="inp num" type="number" step="0.1" min="0" data-gi="otherMinEx"></div>
              <div class="row"><div class="rl"><div class="t">เกณฑ์ไฮไลต์สีเด่น (Ex)</div></div><input class="inp num" type="number" step="1" min="0" data-gi="highlightMinEx"></div>
            </div>
          </div>
        </div>

        <div class="col-stack">
          <div>
            <div class="sec-head">ราคาเมื่อชี้เมาส์ (On Hover Chip)</div>
            <div class="group">
              <div class="row"><div class="rl"><div class="t">แสดงราคาข้าง Tooltip</div><div class="d">แสดงราคาต่อชิ้นและราคารวมกองในกระเป๋า/คลัง</div></div>
                <label class="sw"><input type="checkbox" data-hv="enabled"><span class="track"></span><span class="knob"></span></label></div>
              <div class="row"><div class="rl"><div class="t">เกณฑ์ไฮไลต์สีเด่น (Ex)</div></div>
                <input class="inp num" type="number" step="1" min="0" data-hv="highlightMinEx"></div>
            </div>
          </div>

          <div>
            <div class="sec-head">มูลค่าสต๊าช / กระเป๋า (Stash &amp; Inventory Value)</div>
            <div class="group">
              <div class="row">
                <div class="rl"><div class="t">เปิดการประเมินมูลค่าไอเทมในสต๊าชและกระเป๋า</div><div class="d">อ่านไอเทมที่มองเห็นในแท็บสต๊าชที่เปิดอยู่ แล้วแสดงมูลค่าเป็น Exalted (ปิดไว้เป็นค่าเริ่มต้น ต้องโหลดราคาสำเร็จก่อน)</div></div>
                <label class="sw"><input type="checkbox" data-sv="enabled"><span class="track"></span><span class="knob"></span></label>
              </div>
              <div class="row">
                <div class="rl"><div class="t">แสดงมูลค่าบนไอเทมแต่ละช่อง</div></div>
                <label class="sw"><input type="checkbox" data-sv="showSlotLabels"><span class="track"></span><span class="knob"></span></label>
              </div>
              <div class="row">
                <div class="rl"><div class="t">แสดงยอดรวมและรายการที่แพงที่สุด</div><div class="d">คลิกหัวแผงในเกมเพื่อย่อ/ขยาย</div></div>
                <label class="sw"><input type="checkbox" data-sv="showPanel"><span class="track"></span><span class="knob"></span></label>
              </div>
              <div class="row">
                <div class="rl"><div class="t">รวมกระเป๋าของตัวละคร</div></div>
                <label class="sw"><input type="checkbox" data-sv="includeInventory"><span class="track"></span><span class="knob"></span></label>
              </div>
              <div class="row">
                <div class="rl"><div class="t">มูลค่าขั้นต่ำที่แสดงป้าย (Ex)</div></div>
                <input class="inp num" type="number" step="0.1" min="0" data-sv="minLabelEx">
              </div>
              <div class="row">
                <div class="rl"><div class="t">เกณฑ์ไฮไลต์ (Ex)</div><div class="d">ไอเทมที่มูลค่าถึงค่านี้จะมีกรอบเด่น</div></div>
                <input class="inp num" type="number" step="1" min="0" data-sv="highlightMinEx">
              </div>
              <div class="row">
                <div class="rl"><div class="t">จำนวนรายการแพงสุดที่แสดง</div></div>
                <input class="inp num" type="number" step="1" min="1" max="15" data-sv="topCount">
              </div>
            </div>
          </div>

          <div>
            <div class="sec-head">เสาหิน Expedition (Monolith Rewards)</div>
            <div class="group">
              <div class="row"><div class="rl"><div class="t">เปิดใช้งานคำนวณรางวัลเสาหิน</div><div class="d">ทดลองในเวอร์ชัน 1.0 การทำนายรางวัลและราคาอาจคลาดเคลื่อน (ไอคอนบนแผนที่ยังทำงานแม้ปิดอยู่)</div></div>
                <label class="sw"><input type="checkbox" data-mono="enabled"><span class="track"></span><span class="knob"></span></label></div>
              <div class="row"><div class="rl"><div class="t">มูลค่าขั้นต่ำที่แสดง / ลากเส้น (Ex)</div></div>
                <input class="inp num" type="number" step="1" min="0" data-mono="minValueEx"></div>
              <div class="row"><div class="rl"><div class="t">เกณฑ์ไฮไลต์สีเขียว (Ex)</div></div>
                <input class="inp num" type="number" step="1" min="0" data-mono="highlightMinEx"></div>
              <div class="row"><div class="rl"><div class="t">ซ่อนเสาที่เก็บแล้ว</div></div>
                <label class="sw"><input type="checkbox" data-mono="hideCollected"><span class="track"></span><span class="knob"></span></label></div>
              <div class="row"><div class="rl"><div class="t">แสดงรายการรางวัลบนจอ</div></div>
                <label class="sw"><input type="checkbox" data-mono="showPanel"><span class="track"></span><span class="knob"></span></label></div>
              <div class="row"><div class="rl"><div class="t">แสดงป้ายราคาบนไอคอนแมพ</div></div>
                <label class="sw"><input type="checkbox" data-mono="showMapLabel"><span class="track"></span><span class="knob"></span></label></div>
            </div>
          </div>

          <div>
            <div class="sec-head">ตลาดแลกเงิน (Currency Exchange)</div>
            <div class="group">
              <div class="row"><div class="rl"><div class="t">เปิดตารางความลึกออเดอร์</div></div>
                <label class="sw"><input type="checkbox" data-ce="enabled"><span class="track"></span><span class="knob"></span></label></div>
              <div class="row"><div class="rl"><div class="t">จำนวนแถวสูงสุดต่อฝั่ง</div></div>
                <input class="inp num" type="number" min="1" max="64" data-ce="maxRows"></div>
            </div>
          </div>
        </div>
      </div>
    </section>

    <!-- TAB 7: DEVTOOLS SETTINGS -->
    <section class="view" data-view="expedition" hidden>
        <div class="panel-grid">
          <div class="card" style="grid-column:1/-1">
            <h3 style="display:flex;align-items:center;gap:10px;flex-wrap:wrap">Expedition Explosive Planner
              <span class="tag" id="expStatus">no encounter</span>
              <span style="flex:1"></span>
              <button class="addbtn" id="expStart" style="width:auto;margin:0;padding:7px 14px">&#9654; Start Search</button>
              <button class="chip" id="expStop" style="padding:7px 12px" hidden>&#9632; Stop</button>
              <button class="chip" id="expClear" style="padding:7px 12px">&#10005; Clear</button>
            </h3>
            <div class="row"><div class="rl hint-row">All Expedition settings and scoring live here in the web app. The in-game overlay strictly renders <b>explosive blast circles, pathing lines (#1&ndash;#N), and red X markers on avoided remnants</b>.</div></div>
            <div id="expSummary" class="controls" style="margin:6px 0 10px;gap:10px;flex-wrap:wrap"></div>
            <div id="expStepsWrap" hidden>
              <div style="font-size:12px;opacity:.75;margin:6px 0 4px" id="expScoreHdr"></div>
              <div style="overflow-x:auto"><table id="expStepsTbl" style="width:100%;border-collapse:collapse;font-size:12px;font-family:monospace"></table></div>
            </div>
            <div id="expRemnantsWrap" hidden style="margin-top:10px">
              <div style="font-size:12px;opacity:.75;margin-bottom:4px">Detected Remnants in Area</div>
              <div id="expRemnantsList" style="display:grid;grid-template-columns:repeat(auto-fill,minmax(290px,1fr));gap:6px;font-size:11px"></div>
            </div>
          </div>

          <div class="card" style="grid-column:1/-1">
            <h3>Bricking / Danger Remnants <span class="tag">&middot; avoided by planner &amp; marked with a red X</span></h3>
            <div class="row"><div class="rl hint-row">Toggle mods that brick or threaten your build. Highlighted with a dot when present in your current Expedition.</div></div>
            <div id="expDangerChips" class="controls" style="flex-wrap:wrap;gap:6px;margin-top:6px"></div>
          </div>

          <div class="card">
            <h3>Overlay &amp; Explosives</h3>
            <div class="row"><div class="rl">Enable Expedition overlay</div>
              <label class="sw"><input type="checkbox" data-exp="enabled"><span class="track"></span><span class="knob"></span></label></div>
            <div class="row"><div class="rl">Planned explosive circles<small>purple blast rings for suggested placements</small></div>
              <span class="trow-ctl"><input type="color" class="i-color" data-expc="plannedCircleColor"><label class="sw"><input type="checkbox" data-exp="showPlannedCircles"><span class="track"></span><span class="knob"></span></label></span></div>
            <div class="row"><div class="rl">Placed explosive circles<small>live blast rings for charges you placed</small></div>
              <span class="trow-ctl"><input type="color" class="i-color" data-expc="placedCircleColor"><label class="sw"><input type="checkbox" data-exp="showPlacedCircles"><span class="track"></span><span class="knob"></span></label></span></div>
            <div class="row"><div class="rl">Merge overlapping circles<small>draw outer perimeter only</small></div>
              <label class="sw"><input type="checkbox" data-exp="mergeOverlappingCircles"><span class="track"></span><span class="knob"></span></label></div>
            <div class="row"><div class="rl">Pathing in 3D world<small>connect Detonator &rarr; #1 &rarr; #N</small></div>
              <span class="trow-ctl"><input type="color" class="i-color" data-expc="worldPathColor"><label class="sw"><input type="checkbox" data-exp="showPathInWorld"><span class="track"></span><span class="knob"></span></label></span></div>
            <div class="row"><div class="rl">Pathing on large map</div>
              <span class="trow-ctl"><input type="color" class="i-color" data-expc="mapPathColor"><label class="sw"><input type="checkbox" data-exp="showPathOnMap"><span class="track"></span><span class="knob"></span></label></span></div>
            <div class="row"><div class="rl">Red X on bricking remnants<small>shows why the path curves away</small></div>
              <label class="sw"><input type="checkbox" data-exp="showWarningRemnants"><span class="track"></span><span class="knob"></span></label></div>
            <div class="row"><div class="rl">Hide A* nav lines in Grand Expeditions<small>keeps monolith reward values visible without path clutter</small></div>
              <label class="sw"><input type="checkbox" data-exp="hideNavPathsInExpedition"><span class="track"></span><span class="knob"></span></label></div>
            <div class="row"><div class="rl">Explosives override<small>0 = auto-read from HUD</small></div>
              <input class="numin" type="number" step="1" min="0" max="40" data-expn="explosivesOverride"></div>
            <div class="row"><div class="rl">Radius override (grid)<small>0 = auto (30 + area %)</small></div>
              <input class="numin" type="number" step="1" min="0" max="200" data-expn="radiusOverrideGrid"></div>
            <div class="row"><div class="rl">Range override (grid)<small>0 = auto (87 + area %)</small></div>
              <input class="numin" type="number" step="1" min="0" max="300" data-expn="rangeOverrideGrid"></div>
            <div class="row"><div class="rl">Search time (seconds)</div>
              <input class="numin" type="number" step="0.5" min="0.5" max="30" data-expn="maxSearchSeconds"></div>
            <div class="row"><div class="rl">Search threads</div>
              <input class="numin" type="number" step="1" min="1" max="4" data-expn="searchThreads"></div>
          </div>

          <div class="card">
            <h3>Target Weights</h3>
            <div class="row"><div class="rl">Monolith value weight (per 1 ex)<small>high-value monoliths (e.g. 222 ex) pull the explosive path</small></div><input class="numin" type="number" step="0.1" min="0" max="10" data-expn="monolithExWeight"></div>
            <div class="row"><div class="rl">Runic Monster (map)</div><input class="numin" type="number" step="0.1" min="0" max="20" data-expn="runicMonsterWeight"></div>
            <div class="row"><div class="rl">Runic Monster (logbook)</div><input class="numin" type="number" step="0.1" min="0" max="20" data-expn="runicMonsterLogbookWeight"></div>
            <div class="row"><div class="rl">Normal Monster</div><input class="numin" type="number" step="0.1" min="0" max="10" data-expn="normalMonsterWeight"></div>
            <div class="row"><div class="rl">Currency Chest</div><input class="numin" type="number" step="0.1" min="0" max="20" data-expn="chestCurrencyWeight"></div>
            <div class="row"><div class="rl">League / Artifact Chest</div><input class="numin" type="number" step="0.1" min="0" max="20" data-expn="chestLeagueWeight"></div>
            <div class="row"><div class="rl">Waystone / Map Chest</div><input class="numin" type="number" step="0.1" min="0" max="20" data-expn="chestMapsWeight"></div>
            <div class="row"><div class="rl">Unique Chest</div><input class="numin" type="number" step="0.1" min="0" max="20" data-expn="chestUniquesWeight"></div>
            <div class="row"><div class="rl">Other Chests</div><input class="numin" type="number" step="0.1" min="0" max="20" data-expn="chestOtherWeight"></div>
            <div class="row"><div class="rl">Logbook Cave (Runic &times; / Artifact &times;)</div>
              <span class="trow-ctl"><input class="numin" type="number" step="1" min="0" max="20" data-expn="logbookCaveRunicMul" style="width:54px"><input class="numin" type="number" step="1" min="0" max="20" data-expn="logbookCaveArtifactMul" style="width:54px"></span></div>
            <div class="row"><div class="rl">Logbook Boss (Runic &times;)</div><input class="numin" type="number" step="1" min="0" max="30" data-expn="logbookBossRunicMul"></div>
            <div class="controls" style="margin-top:10px">
              <button class="chip" id="expReset">Reset Defaults</button>
              <span class="saved" id="savedMsgExp">&#10003; saved</span>
            </div>
          </div>

          <div class="card" style="grid-column:1/-1">
            <h3>Remnant Upside Modifiers <span class="tag">&middot; Multiplier &times; (1 + Increase) applied to same &amp; later explosives</span></h3>
            <div id="expUpsideTable" style="display:grid;grid-template-columns:repeat(auto-fill,minmax(260px,1fr));gap:8px;margin-top:6px"></div>
          </div>
        </div>
      </section>

    <section class="view" data-view="settings" hidden>
      <div class="grid-2">
        <div class="col-stack">
          <div>
            <div class="sec-head">การแสดงผลเรดาร์ (Radar Display)</div>
            <div class="group">
              <div class="row">
                <div class="rl"><div class="t">แสดงพื้นผิวทางเดิน (Show terrain)</div><div class="d">วาดแผนที่พื้นที่เดินได้บน Overlay</div></div>
                <label class="sw"><input type="checkbox" data-set="showTerrain"><span class="track"></span><span class="knob"></span></label>
              </div>
              <div class="row">
                <div class="rl"><div class="t">เอนทิตีที่อยู่ไกล (Distant entities)</div><div class="d">อ่านรายการเอนทิตีที่ "หลับ" เพื่อแสดงมอนสเตอร์/หีบที่ยังไม่เข้าใกล้ (ทดลอง ปิดไว้เป็นค่าเริ่มต้น)</div></div>
                <label class="sw"><input type="checkbox" data-set="showDistantEntities"><span class="track"></span><span class="knob"></span></label>
              </div>
              <div class="row">
                <div class="rl"><div class="t">แสดงชื่อแผนที่ (Show map names)</div><div class="d">เปิดหรือปิดป้ายชื่อจุดเปลี่ยนโซน / แลนด์มาร์กบนหน้าจอ</div></div>
                <label class="sw"><input type="checkbox" data-set="showMapNames"><span class="track"></span><span class="knob"></span></label>
              </div>
              <div class="row">
                <div class="rl"><div class="t">แสดงจุดตำแหน่งผู้เล่น (Player blip)</div><div class="d">จุดสีฟ้าตรงกลางตำแหน่งตัวละคร</div></div>
                <label class="sw"><input type="checkbox" data-set="showPlayerBlip"><span class="track"></span><span class="knob"></span></label>
              </div>
              <div class="row">
                <div class="rl"><div class="t">แสดง Overlay ตลอดเวลา</div><div class="d">วาดทับแม้ไม่ได้โฟกัสหน้าต่างเกม (สะดวกตอนปรับค่าในเว็บ)</div></div>
                <label class="sw"><input type="checkbox" data-set="alwaysShowOverlay"><span class="track"></span><span class="knob"></span></label>
              </div>
              <div class="row">
                <div class="rl"><div class="t">ซ่อนเอนทิตีขยะ (Hide junk entities)</div><div class="d">ตัดเอฟเฟกต์และวัตถุตกแต่งที่ไม่จำเป็นออก</div></div>
                <label class="sw"><input type="checkbox" data-set="hideJunk"><span class="track"></span><span class="knob"></span></label>
              </div>
              <div class="row">
                <div class="rl"><div class="t">วาดเส้นนำทาง A* (Navigation paths)</div><div class="d">ลากเส้นนำทางไปยังจุดสำคัญที่เลือกไว้</div></div>
                <label class="sw"><input type="checkbox" data-set="showPath"><span class="track"></span><span class="knob"></span></label>
              </div>
              <div class="row">
                <div class="rl"><div class="t">ใช้ชื่อแลนด์มาร์กที่ตั้งไว้</div><div class="d">แสดงชื่อบอส / ทางออก / จุดรางวัลตามฐานข้อมูล</div></div>
                <label class="sw"><input type="checkbox" data-set="useCuratedLandmarks"><span class="track"></span><span class="knob"></span></label>
              </div>
              <div class="row">
                <div class="rl"><div class="t">ออโต้นำทาง (Auto-path tags)</div><div class="d">กดเลือกประเภทที่ให้ลากเส้นไปหาอัตโนมัติ (ไฟเขียว = เปิด)</div></div>
              </div>
              <div class="row"><div id="apChips" class="flex-row">
                <span class="chip" data-apchip="autoPathNextMap" title="ลากเส้นไปประตู / ทางออก / พอร์ทัลอัตโนมัติ">แมพถัดไป [Next Map]</span>
                <span class="chip" data-apchip="autoPathStatOrPoint" title="รวมแท่นบูชา ศาลเจ้า โมโนลิธ ซิทาเดล และบอส (มอนสเตอร์ Unique)">พ้อย / สเตตัส / บอส [+Point/Stat]</span>
                <span class="chip" data-apchip="autoPathQuestItem" title="คีย์เวิร์ดกว้างมาก (chest, item, expedition) แนะนำให้ปิดไว้ก่อน">เควส / ไอเทม [Quest]</span>
              </div></div>
              <div class="row">
                <div class="rl"><div class="t">ปรับความสูงเส้นนำทาง (Path Z offset)</div><div class="d">เส้นลอยเหนือพื้น → ลองใส่ค่าติดลบ เช่น -30 / จมพื้น → ใส่ค่าบวก (หน่วยโลกเกม, 0 = ค่าเดิม)</div></div>
                <input class="inp num" type="number" step="5" min="-600" max="600" data-set="pathGroundZOffset">
              </div>
              <div class="row">
                <div class="rl"><div class="t">จำกัดเฟรมเรต Overlay (FPS Cap)</div><div class="d">ค่าที่แนะนำคือ 60–144 FPS</div></div>
                <input class="inp num" type="number" min="15" max="360" data-set="fpsCap">
              </div>
            </div>
          </div>

          <div>
            <div class="sec-head">สีพื้นผิวแผนที่ (Terrain Appearance)</div>
            <div class="group">
              <div class="row">
                <div class="rl"><div class="t">สีพื้นทางเดิน (Interior fill)</div></div>
                <div class="flex-row">
                  <input type="color" data-tcolor="interiorColor">
                  <input type="range" min="0" max="100" data-topacity="interiorOpacity">
                  <span class="mono" style="width:36px;text-align:right" data-topv="interiorOpacity">—</span>
                </div>
              </div>
              <div class="row">
                <div class="rl"><div class="t">สีเส้นขอบกำแพง (Wall edge)</div></div>
                <div class="flex-row">
                  <input type="color" data-tcolor="edgeColor">
                  <input type="range" min="0" max="100" data-topacity="edgeOpacity">
                  <span class="mono" style="width:36px;text-align:right" data-topv="edgeOpacity">—</span>
                </div>
              </div>
            </div>
          </div>

          <div>
            <div class="sec-head">ปรับตำแหน่งแผนที่ (Map Calibration)</div>
            <div class="group">
              <div class="row"><div class="rl"><div class="t">ตัวคูณสเกล (Scale multiplier)</div></div><input class="inp num" type="number" step="0.01" data-set="scaleMul"></div>
              <div class="row"><div class="rl"><div class="t">ชดเชยแกน X (Offset X)</div></div><input class="inp num" type="number" step="1" data-set="offX"></div>
              <div class="row"><div class="rl"><div class="t">ชดเชยแกน Y (Offset Y)</div></div><input class="inp num" type="number" step="1" data-set="offY"></div>
            </div>
          </div>
        </div>

        <div class="col-stack">
          <div>
            <div class="sec-head">หน้าตาแดชบอร์ด (Appearance)</div>
            <div class="group">
              <div class="row"><div class="rl"><div class="t">ขยายแถบเมนูด้านซ้าย (Expand Sidebar)</div><div class="d">แสดงชื่อเมนูเต็มคู่กับไอคอน</div></div>
                <label class="sw"><input type="checkbox" id="optExpandRail"><span class="track"></span><span class="knob"></span></label></div>
              <div class="row"><div class="rl"><div class="t">ขนาดตัวอักษร (UI Scale)</div></div>
                <select class="inp" id="optUiScale">
                  <option value="12">Compact (12px)</option>
                  <option value="13" selected>Normal (13px)</option>
                  <option value="14.5">Large (14.5px)</option>
                </select></div>
            </div>
          </div>
          <div>
            <div class="sec-head">กดยาอัตโนมัติ (Auto-Flask — F8)</div>
            <div class="group">
              <div class="row"><div class="rl"><div class="t">เงื่อนไขกดขวดเลือด</div></div>
                <select class="inp" data-set="lifeFlaskMode">
                  <option value="Health">Health %</option>
                  <option value="EnergyShield">Energy Shield %</option>
                  <option value="Either">Either (HP หรือ ES)</option>
                </select></div>
              <div class="row"><div class="rl"><div class="t">เกณฑ์กดขวดเลือด (%)</div></div><input class="inp num" type="number" min="0" max="100" data-set="lifeThresholdPct"></div>
              <div class="row"><div class="rl"><div class="t">เกณฑ์กดเมื่อ ES ต่ำกว่า (%)</div></div><input class="inp num" type="number" min="0" max="100" data-set="esThresholdPct"></div>
              <div class="row"><div class="rl"><div class="t">เกณฑ์กดขวดมานา (%)</div></div><input class="inp num" type="number" min="0" max="100" data-set="manaThresholdPct"></div>
              <div class="row"><div class="rl"><div class="t">ปุ่มขวดเลือด / ขวดมานา</div></div>
                <div class="flex-row">
                  <span>HP:</span><input class="inp keyin" maxlength="1" data-set="lifeKey">
                  <span>MP:</span><input class="inp keyin" maxlength="1" data-set="manaKey">
                </div></div>
              <div class="row"><div class="rl"><div class="t">คูลดาวน์ขวดเลือด / มานา (ms)</div></div>
                <div class="flex-row">
                  <input class="inp num" type="number" step="100" min="0" data-set="lifeCooldownMs">
                  <input class="inp num" type="number" step="100" min="0" data-set="manaCooldownMs">
                </div></div>
            </div>
          </div>

          <div>
            <div class="sec-head">หลอดเลือดมอนสเตอร์ (Monster HP Bars)</div>
            <div class="group">
              <div class="hpgrid">
                <span class="hph">เปิด</span><span class="hph">ระดับ</span><span class="hph">ความกว้าง</span><span class="hph">ขอบ</span><span class="hph">หนา</span>
                <input type="checkbox" data-set="hpBarNormal"><span>Normal</span>
                <input class="inp" type="number" min="4" data-hp="widthNormal">
                <input type="color" data-hpcolor="borderColorNormal">
                <input class="inp" type="number" step="0.5" min="0" max="20" data-hp="borderNormal">

                <input type="checkbox" data-set="hpBarMagic"><span style="color:var(--magic)">Magic</span>
                <input class="inp" type="number" min="4" data-hp="widthMagic">
                <input type="color" data-hpcolor="borderColorMagic">
                <input class="inp" type="number" step="0.5" min="0" max="20" data-hp="borderMagic">

                <input type="checkbox" data-set="hpBarRare"><span style="color:var(--rare)">Rare</span>
                <input class="inp" type="number" min="4" data-hp="widthRare">
                <input type="color" data-hpcolor="borderColorRare">
                <input class="inp" type="number" step="0.5" min="0" max="20" data-hp="borderRare">

                <input type="checkbox" data-set="hpBarUnique"><span style="color:var(--unique)">Unique</span>
                <input class="inp" type="number" min="4" data-hp="widthUnique">
                <input type="color" data-hpcolor="borderColorUnique">
                <input class="inp" type="number" step="0.5" min="0" max="20" data-hp="borderUnique">
              </div>
              <div class="row">
                <div class="flex-row" style="gap:14px">
                  <label class="flex-row">สูง <input class="inp sz" type="number" min="1" max="30" data-hp="height"></label>
                  <label class="flex-row">Offset X <input class="inp sz" type="number" data-hp="offsetX"></label>
                  <label class="flex-row">Offset Y <input class="inp sz" type="number" data-hp="offsetY"></label>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>
    </section>
  </div>
</div>

<script>
const $ = s => document.querySelector(s);
const $$ = s => [...document.querySelectorAll(s)];
const esc = s => (s||'').replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;').replace(/"/g,'&quot;');
const pct = o => Math.round((o==null?1:o)*100);

let state=null, zone=null, navSelected=new Set(), entitiesCache=[], landmarksCache=[];
let activeTab='overview', entCatFilter='', entQuery='';
let atlasData=null, atlasHl=null, atlasNav=null, atlasArrow=null, atlasHlSelOnly=false, atlasGroup='all';

const TAB_TITLES = {
  overview: 'ภาพรวมและเส้นทางนำทาง (Overview)',
  filters: 'กฎการแสดงผลและตัวกรอง (Display Rules)',
  entities: 'เอนทิตีและจุดสำคัญในแมพ (Live Radar)',
  landmarks: 'จัดการป้ายแลนด์มาร์ก (Curated Landmarks)',
  atlas: 'แผนที่เอนด์เกม (Endgame Atlas)',
  value: 'ระบบประเมินราคาไอเทม (Item Value & Economy)',
  settings: 'ตั้งค่าระบบ (DevTools Settings)'
};

/* ── Navigation Tabs ── */
$$('.rail .navbtn').forEach(btn => btn.onclick = () => {
  activeTab = btn.dataset.tab;
  $$('.rail .navbtn').forEach(x => x.classList.toggle('on', x === btn));
  $$('.view').forEach(v => v.hidden = v.dataset.view !== activeTab);
  $('#pageTitleTxt').textContent = TAB_TITLES[activeTab] || activeTab;
  const svg = btn.querySelector('svg');
  if (svg) $('#pageTitle svg').innerHTML = svg.innerHTML;

  if (activeTab === 'overview') { refreshNavAndWorld(); }
  if (activeTab === 'expedition') { pollExpedition(true); }
  if (activeTab === 'settings') { loadSettings(); }
  if (activeTab === 'value') { loadSettings(); pollPrices(); }
  if (activeTab === 'filters') { loadFilters(); }
  if (activeTab === 'entities') { loadEntities(); }
  if (activeTab === 'landmarks') { loadLandmarks(); }
  if (activeTab === 'atlas') { if (!atlasData) loadAtlas(); else renderAtlas(); }
});

/* ── Appearance Preferences (Local Storage) ── */
$('#optExpandRail').onchange = e => {
  $('#appShell').classList.toggle('expanded', e.target.checked);
  localStorage.setItem('poe2_rail_exp', e.target.checked ? '1' : '0');
};
$('#optUiScale').onchange = e => {
  document.body.style.fontSize = e.target.value + 'px';
  localStorage.setItem('poe2_ui_scale', e.target.value);
};
if (localStorage.getItem('poe2_rail_exp') === '1') {
  $('#optExpandRail').checked = true;
  $('#appShell').classList.add('expanded');
}
if (localStorage.getItem('poe2_ui_scale')) {
  const sc = localStorage.getItem('poe2_ui_scale');
  $('#optUiScale').value = sc;
  document.body.style.fontSize = sc + 'px';
}

/* ── Same-Origin API Helpers ── */
async function getJSON(u){ const r=await fetch(u,{cache:'no-store'}); if(!r.ok) throw new Error(r.status); return r.json(); }
function flashSaved(){
  const b=$('#savedBadge'); if(!b) return;
  b.classList.add('show'); clearTimeout(b._t);
  b._t=setTimeout(()=>b.classList.remove('show'), 1200);
}
function setConn(live){
  $('#connPill').classList.toggle('live', live);
  $('#connTxt').textContent = live ? 'เชื่อมต่อแล้ว (Live)' : 'ขาดการเชื่อมต่อ (Offline)';
}

async function tick(){
  try{
    state = await getJSON('/state');
    setConn(true);
    try{ zone = await getJSON('/api/zone'); }catch(_){ zone=null; }
    renderState();
    if(activeTab === 'overview') await refreshNavAndWorld();
    if(activeTab === 'value') pollPrices();
    if(activeTab === 'expedition') pollExpedition(false);
  }catch(_){ setConn(false); }
}

/* ── Overview & A* Navigation Sync (/api/nav, /landmarks, /entities) ── */
async function refreshNavAndWorld(){
  try{
    const nav = await getJSON('/api/nav');
    navSelected = new Set((nav.selected || []).map(x => x.id));
  }catch(_){}
  try{ landmarksCache = await getJSON('/landmarks') || []; }catch(_){}
  try{ entitiesCache = await getJSON('/entities?limit=250') || []; }catch(_){}
  renderNavList();
}

async function toggleNav(id){
  try{
    const res = await fetch('/api/nav',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({toggle:id})});
    const j = await res.json();
    if(j && j.selected) navSelected = new Set(j.selected.map(x => x.id));
    flashSaved();
    renderNavList();
    if(activeTab === 'entities') renderEntitiesTable();
  }catch(_){}
}

$('#navClearBtn').onclick = async () => {
  try{
    await fetch('/api/nav',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({clear:true})});
    navSelected.clear();
    flashSaved();
    renderNavList();
  }catch(_){}
};

function renderNavList(){
  const host = $('#navList'); if(!host) return;
  const items = [];
  landmarksCache.forEach((l, idx) => {
    const id = 't:' + (l.path || idx);
    items.push({ id, name: l.curatedName || l.name || l.path, tag: 'Landmark', dist: l.dist || 0 });
  });
  entitiesCache.filter(e => e.poi || e.rarity === 'Unique' || e.category === 'Transition').forEach(e => {
    const id = 'e:' + e.id;
    items.push({ id, name: e.name || e.metadata, tag: e.category, dist: e.dist || 0 });
  });
  if(!items.length){
    host.innerHTML = '<div class="row"><div class="rl"><div class="d">ยังไม่มีจุดสำคัญในโซนนี้ (หรือยังไม่ได้เข้าเล่นในแมพ)</div></div></div>';
    return;
  }
  host.innerHTML = items.slice(0, 40).map(it => {
    const sel = navSelected.has(it.id);
    return `<div class="nav-item${sel?' sel':''}" data-nid="${esc(it.id)}">
      <span class="nav-dot"></span>
      <span class="nav-title" title="${esc(it.name)}">${esc(it.name)}</span>
      <span class="nav-tag">${esc(it.tag)}</span>
      <span class="mono" style="color:var(--ink-dim);font-size:11.5px">${it.dist}m</span>
    </div>`;
  }).join('');
  $$('#navList .nav-item').forEach(row => row.onclick = () => toggleNav(row.dataset.nid));
}

/* ── Live Entities Tab ── */
async function loadEntities(){
  try{
    const nav = await getJSON('/api/nav');
    navSelected = new Set((nav.selected || []).map(x => x.id));
  }catch(_){}
  try{ entitiesCache = await getJSON('/entities?limit=500') || []; }catch(_){ entitiesCache=[]; }
  renderEntitiesTable();
}
function renderEntitiesTable(){
  const tb = $('#entTbody'); if(!tb) return;
  let rows = entitiesCache;
  if(entCatFilter === '__poi') rows = rows.filter(e => e.poi);
  else if(entCatFilter === '__elite') rows = rows.filter(e => e.rarity === 'Rare' || e.rarity === 'Unique');
  else if(entCatFilter) rows = rows.filter(e => (e.category||'').toLowerCase() === entCatFilter.toLowerCase());
  if(entQuery) rows = rows.filter(e => ((e.name||'')+' '+(e.metadata||'')).toLowerCase().includes(entQuery));
  tb.innerHTML = rows.slice(0, 300).map(e => {
    const nid = 'e:' + e.id;
    const sel = navSelected.has(nid);
    // สัญลักษณ์เทียบกับมินิแมปในเกม: ธง POI (บอส/จุดสำคัญ) · อีลิท (Rare/Unique) · จุดแดง (มอนปกติ)
    const mm = e.poi
      ? `<span style="color:#ffd24a;font-weight:700">&#9873; POI${e.iconComplete?' (เสร็จแล้ว)':''}</span>`
      : (e.category === 'Monster'
          ? ((e.rarity === 'Rare' || e.rarity === 'Unique') ? '<span style="color:var(--rare)">อีลิท</span>' : '<span style="color:var(--ink-faint)">จุดแดง</span>')
          : '<span style="color:var(--ink-faint)">—</span>');
    return `<tr style="cursor:pointer" data-eid="${esc(nid)}">
      <td><span class="chip${sel?' on':''}" style="padding:2px 8px">${sel?'กำลังนำทาง':'ปักหมุด'}</span></td>
      <td>${esc(e.category)}</td>
      <td title="${esc(e.metadata)}"><b>${esc(e.name||'—')}</b> <span class="mono" style="color:var(--ink-faint);font-size:11px">${esc(e.metadata)}</span></td>
      <td class="rar-${esc(e.rarity)}">${esc(e.rarity)}</td>
      <td>${mm}</td>
      <td class="mono">${e.dist}m</td>
      <td class="mono">(${Math.round(e.x)}, ${Math.round(e.y)})</td>
    </tr>`;
  }).join('') || '<tr><td colspan="7" style="text-align:center;color:var(--ink-dim);padding:24px">ไม่พบข้อมูลเอนทิตี</td></tr>';
  $$('#entTbody tr[data-eid]').forEach(tr => tr.onclick = () => toggleNav(tr.dataset.eid));
}
$$('[data-ecat]').forEach(c => c.onclick = () => {
  entCatFilter = c.dataset.ecat;
  $$('[data-ecat]').forEach(x => x.classList.toggle('on', x === c));
  renderEntitiesTable();
});
$('#entSearch').oninput = e => { entQuery = e.target.value.toLowerCase(); renderEntitiesTable(); };
$('#entRefreshBtn').onclick = loadEntities;

/* ── Settings & Sub-Objects Sync (/api/settings) ── */
let hpBars=null, terrain=null, gi=null, hover=null, mono=null, ce=null;
const charToVk = s => { const c=(s||'').trim().toUpperCase().charCodeAt(0); return isNaN(c)?0:c; };
const vkToChar = v => v ? String.fromCharCode(v) : '';

async function loadSettings(){
  try{
    const s = await getJSON('/api/settings');
    $$('[data-set]').forEach(el=>{
      const k=el.dataset.set;
      if(el.type==='checkbox') el.checked=!!s[k];
      else if(el.classList.contains('keyin')) el.value=vkToChar(s[k]);
      else if(s[k]!==undefined) el.value=s[k];
    });
    $$('[data-apchip]').forEach(c=>c.classList.toggle('on', !!s[c.dataset.apchip]));
    // Auto-Flask toggle sync (header)
    const afToggle = $('#autoFlaskToggle');
    if (afToggle) afToggle.checked = !!s.autoFlaskEnabled;
    hpBars = s.hpBars || null;
    terrain = s.terrain || null;
    gi = s.groundItems || {};
    hover = s.hoverPrice || {};
    sv = s.stashValue || {};
    mono = s.monoliths || {};
    ce = s.currencyExchange || {};
    renderHpBars(); renderTerrain(); renderGround(); renderHover(); renderStashValue(); renderMono(); renderExchange();
  }catch(_){}
}
async function saveSetting(key,val){
  try{
    await fetch('/api/settings',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({[key]:val})});
    flashSaved();
  }catch(_){}
}
function wireSettings(){
  $$('[data-set]').forEach(el=>{
    const k=el.dataset.set;
    if(el.type==='checkbox') el.onchange=()=>saveSetting(k,el.checked);
    else if(el.classList.contains('keyin')) el.onchange=()=>{ const vk=charToVk(el.value); if(vk) saveSetting(k,vk); el.value=vkToChar(vk); };
    else if(el.tagName==='SELECT') el.onchange=()=>saveSetting(k,el.value);
    else el.onchange=()=>{ const v=parseFloat(el.value); if(!isNaN(v)) saveSetting(k,v); };
  });
  // Auto-path tag chips: click toggles the matching boolean setting
  $$('[data-apchip]').forEach(c=>c.onclick=()=>{ const on=!c.classList.contains('on'); c.classList.toggle('on',on); saveSetting(c.dataset.apchip,on); });
  // Auto-Flask toggle (header)
  const afToggle = $('#autoFlaskToggle');
  if (afToggle) afToggle.onchange = () => saveSetting('autoFlaskEnabled', afToggle.checked);
}

function renderHpBars(){
  if(!hpBars) return;
  $$('[data-hp]').forEach(el=>{ if(hpBars[el.dataset.hp]!==undefined) el.value=hpBars[el.dataset.hp]; });
  $$('[data-hpcolor]').forEach(el=>{ el.value=hpBars[el.dataset.hpcolor]||'#ffffff'; });
}
function wireHpBars(){
  $$('[data-hp]').forEach(el=>{ el.onchange=()=>{ const v=parseFloat(el.value); if(!isNaN(v)&&hpBars){ hpBars[el.dataset.hp]=v; saveSetting('hpBars',hpBars); } }; });
  $$('[data-hpcolor]').forEach(el=>{ el.onchange=()=>{ if(hpBars){ hpBars[el.dataset.hpcolor]=el.value; saveSetting('hpBars',hpBars); } }; });
}

function renderTerrain(){
  if(!terrain) return;
  $$('[data-tcolor]').forEach(el=>{ el.value=terrain[el.dataset.tcolor]||'#ffffff'; });
  $$('[data-topacity]').forEach(el=>{ el.value=Math.round((terrain[el.dataset.topacity]??1)*100); });
  $$('[data-topv]').forEach(el=>{ el.textContent=Math.round((terrain[el.dataset.topv]??1)*100)+'%'; });
}
function wireTerrain(){
  $$('[data-tcolor]').forEach(el=>{ el.onchange=()=>{ if(terrain){ terrain[el.dataset.tcolor]=el.value; saveSetting('terrain',terrain); } }; });
  $$('[data-topacity]').forEach(el=>{
    const k=el.dataset.topacity, v=$(`[data-topv="${k}"]`);
    el.oninput=()=>{ if(v) v.textContent=el.value+'%'; };
    el.onchange=()=>{ if(terrain){ terrain[k]=(+el.value)/100; saveSetting('terrain',terrain); } };
  });
}

function renderGround(){
  if(!gi) return;
  $$('[data-gi]').forEach(el=>{
    const k=el.dataset.gi;
    if(el.type==='checkbox') el.checked=!!gi[k];
    else if(gi[k]!==undefined && gi[k]!==null) el.value=gi[k];
  });
  const cats=new Set((gi.categories||[]).map(c=>(c||'').toLowerCase()));
  $$('#giCats .chip').forEach(c=>c.classList.toggle('on', cats.has(c.dataset.gicat.toLowerCase())));
}
function wireGround(){
  $$('[data-gi]').forEach(el=>{
    const k=el.dataset.gi;
    if(el.type==='checkbox') el.onchange=()=>{ gi=gi||{}; gi[k]=el.checked; saveSetting('groundItems',gi); };
    else if(el.type==='text') el.onchange=()=>{ gi=gi||{}; gi[k]=el.value.trim(); saveSetting('groundItems',gi); };
    else el.onchange=()=>{ const v=parseFloat(el.value); if(!isNaN(v)){ gi=gi||{}; gi[k]=v; saveSetting('groundItems',gi); } };
  });
  $$('#giCats .chip').forEach(c=>c.onclick=()=>{
    c.classList.toggle('on'); gi=gi||{};
    gi.categories=$$('#giCats .chip.on').map(x=>x.dataset.gicat);
    saveSetting('groundItems',gi);
  });
}
let sv = null;
function renderStashValue(){
  if(!sv) return;
  $$('[data-sv]').forEach(el=>{
    const key=el.dataset.sv;
    if(el.type==='checkbox') el.checked=!!sv[key];
    else if(sv[key]!==undefined) el.value=sv[key];
  });
}
function wireStashValue(){
  $$('[data-sv]').forEach(el=>el.addEventListener('change',()=>{
    if(!sv)return;
    const value=el.type==='checkbox'?el.checked:Number(el.value);
    if(el.type!=='checkbox'&&!Number.isFinite(value))return;
    sv[el.dataset.sv]=value;
    saveSetting('stashValue',sv);
  }));
}
function renderHover(){
  if(!hover) return;
  $$('[data-hv]').forEach(el=>{
    const k=el.dataset.hv;
    if(el.type==='checkbox') el.checked=!!hover[k];
    else if(hover[k]!==undefined && hover[k]!==null) el.value=hover[k];
  });
}
function wireHover(){
  $$('[data-hv]').forEach(el=>{
    const k=el.dataset.hv;
    if(el.type==='checkbox') el.onchange=()=>{ hover=hover||{}; hover[k]=el.checked; saveSetting('hoverPrice',hover); };
    else el.onchange=()=>{ const v=parseFloat(el.value); if(!isNaN(v)){ hover=hover||{}; hover[k]=v; saveSetting('hoverPrice',hover); } };
  });
}
function renderMono(){
  if(!mono) return;
  $$('[data-mono]').forEach(el=>{
    const k=el.dataset.mono;
    if(el.type==='checkbox') el.checked=!!mono[k];
    else if(mono[k]!==undefined && mono[k]!==null) el.value=mono[k];
  });
}
function wireMono(){
  $$('[data-mono]').forEach(el=>{
    const k=el.dataset.mono;
    if(el.type==='checkbox') el.onchange=()=>{ mono=mono||{}; mono[k]=el.checked; saveSetting('monoliths',mono); };
    else el.onchange=()=>{ const v=parseFloat(el.value); if(!isNaN(v)){ mono=mono||{}; mono[k]=v; saveSetting('monoliths',mono); } };
  });
}
function renderExchange(){
  if(!ce) return;
  $$('[data-ce]').forEach(el=>{
    const k=el.dataset.ce;
    if(el.type==='checkbox') el.checked=!!ce[k];
    else if(ce[k]!==undefined && ce[k]!==null) el.value=ce[k];
  });
}
function wireExchange(){
  $$('[data-ce]').forEach(el=>{
    const k=el.dataset.ce;
    if(el.type==='checkbox') el.onchange=()=>{ ce=ce||{}; ce[k]=el.checked; saveSetting('currencyExchange',ce); };
    else el.onchange=()=>{ const v=parseFloat(el.value); if(!isNaN(v)){ ce=ce||{}; ce[k]=v; saveSetting('currencyExchange',ce); } };
  });
}
async function pollPrices(){
  try{
    const p = await getJSON('/api/prices');
    const st = $('#priceStatus'), lg = $('#giLeague');
    if(lg && p.league) lg.placeholder = p.league + ' (auto)';
    if(st) st.textContent = p.loaded ? `${p.league||'?'} — ${p.count||0} รายการ` : (p.status||'กำลังโหลดราคา...');
  }catch(_){}
}

/* ── Icon Library & Display Rules (/api/icons, /api/display-rules, /api/hidden) ── */
let ICONS=[]; const ICONMAP={};
async function loadIcons(){
  try{ ICONS=await getJSON('/api/icons')||[]; }catch(_){ ICONS=[]; }
  for(const k in ICONMAP) delete ICONMAP[k];
  ICONS.forEach(d=>ICONMAP[(d.name||'').toLowerCase()]=d);
}
const iconDef=name=>ICONMAP[(name||'').toLowerCase()]||null;
function iconSvg(name,color){
  const d=iconDef(name); if(!d) return '';
  return `<svg viewBox="${d.viewBox}" preserveAspectRatio="xMidYMid meet">`
    + (d.paths||[]).map(p=>`<path d="${esc(p)}" fill="${color||'currentColor'}"/>`).join('') + `</svg>`;
}
function pickerHtml(name,color){
  const d=iconDef(name), nm=d?d.name:(name||'Circle');
  return `<span class="iconpick" data-val="${esc(nm)}"><span class="ipreview" style="color:${color||'var(--ink)'}">${iconSvg(nm,color)}</span><span>${esc(nm)}</span></span>`;
}
let _iconPop=null;
function openIconPicker(anchor,current,cb){
  if(!_iconPop){
    _iconPop=document.createElement('div'); _iconPop.id='iconPop'; document.body.appendChild(_iconPop);
    document.addEventListener('mousedown',e=>{ if(_iconPop.classList.contains('open') && !_iconPop.contains(e.target) && !e.target.closest('.iconpick')) _iconPop.classList.remove('open'); });
  }
  _iconPop.innerHTML='<div class="ipop-grid">'+ICONS.map(d=>`<div class="ipop-cell" data-n="${esc(d.name)}">${iconSvg(d.name)}<span>${esc(d.name)}</span></div>`).join('')+'</div>';
  _iconPop.querySelectorAll('.ipop-cell').forEach(c=>c.onclick=()=>{ _iconPop.classList.remove('open'); cb(c.dataset.n); });
  _iconPop.classList.add('open');
  const r=anchor.getBoundingClientRect();
  _iconPop.style.left=Math.max(8,Math.min(r.left,innerWidth-280))+'px';
  _iconPop.style.top=Math.min(r.bottom+4,innerHeight-290)+'px';
}

let hidden=[], drules=[];
const DR_CATS=['Monster','Chest','Npc','Object','Other','Transition','Player','Tile'];
const DR_SELECTS=[['rarity','Rarity',['Normal','Magic','Rare','Unique']],['reaction','Reaction',['Hostile','Friendly']],
  ['life','Life',['Alive','Dead']],['chest','Chest',['Opened','Unopened']],['poi','POI',['Yes','No']],['encounter','Encounter',['Active','Complete']]];

async function saveDrules(){ try{ await fetch('/api/display-rules',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({rules:drules})}); flashSaved(); }catch(_){} }
async function loadDrules(){ try{ const r=await getJSON('/api/display-rules'); drules=r.rules||[]; }catch(_){ drules=[]; } renderDrules(); }
async function postHidden(body){ try{ await fetch('/api/hidden',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(body)}); flashSaved(); }catch(_){} }
async function loadFilters(){
  try{ const r=await getJSON('/api/mods'); let dl=$('#modVocab'); if(!dl){ dl=document.createElement('datalist'); dl.id='modVocab'; document.body.appendChild(dl); } dl.innerHTML=(r.mods||[]).map(m=>`<option value="${esc(m)}">`).join(''); }catch(_){}
  await loadDrules();
  try{ const h=await getJSON('/api/hidden'); hidden=h.patterns||[]; }catch(_){ hidden=[]; }
  renderHidden();
}

function drSummary(r){
  const p=[(r.categories&&r.categories.length)?r.categories.join('/'):'ทุกประเภท'];
  if(r.match&&r.match.length) p.push('“'+r.match.join(', ')+'”');
  if(r.mods&&r.mods.length) p.push('mods: '+r.mods.join(', '));
  ['rarity','reaction','life','chest','poi','encounter'].forEach(f=>{ if(r[f]) p.push(r[f]); });
  return esc(p.join(' · '));
}
function renderDrules(){
  const host=$('#drList'); if(!host) return;
  host.innerHTML = drules.length ? drules.map((r,i)=>{
    const open=!!r._open, cats=r.categories||[];
    const body=open?`<div class="drbody">
      <div class="flex-row"><input class="inp dr-name" style="flex:1" value="${esc(r.name)}" placeholder="ชื่อกฎ"></div>
      <input class="inp mono dr-match" placeholder="metadata terms คั่นด้วยจุลภาค (เว้นว่าง = ทุกตัว)" value="${esc((r.match||[]).join(', '))}">
      <input class="inp mono dr-mods" list="modVocab" placeholder="monster mods คั่นด้วยจุลภาค (เช่น Aura, ManaSiphon)" value="${esc((r.mods||[]).join(', '))}">
      <div class="flex-row">${DR_CATS.map(c=>`<label class="chip${cats.includes(c)?' on':''}"><input type="checkbox" style="display:none" class="dr-cat" data-cat="${c}"${cats.includes(c)?' checked':''}>${c}</label>`).join('')}</div>
      <div class="flex-row">${DR_SELECTS.map(([f,l,o])=>`<label style="font-size:11px;color:var(--ink-dim)">${l} <select class="inp dr-cond" data-f="${f}"><option value="">any</option>${o.map(x=>`<option${r[f]===x?' selected':''}>${x}</option>`).join('')}</select></label>`).join('')}</div>
      <div class="flex-row">
        <label class="flex-row" style="color:var(--danger)"><input type="checkbox" class="dr-hide"${r.hide?' checked':''}> ซ่อน (Hide)</label>
        ${pickerHtml(r.shape,r.color)}
        <input type="color" class="dr-color" value="${r.color||'#ffffff'}">
        <input type="range" class="dr-op" min="0" max="100" value="${pct(r.opacity)}" style="width:80px">
        <input class="inp sz dr-size" type="number" step="0.1" min="0.5" value="${r.size}">
        <input class="inp dr-label" style="flex:1;min-width:90px" value="${esc(r.label||'')}" placeholder="ป้ายกำกับเพิ่มเติม">
        <label class="flex-row" style="color:var(--accent)"><input type="checkbox" class="dr-nav"${r.navigable?' checked':''}> ลากเส้นอัตโนมัติ (Auto-path)</label>
      </div>
    </div>`:'';
    return `<div class="drrow${r.enabled?'':' off'}" data-i="${i}">
      <div class="drhead">
        <label class="sw"><input type="checkbox" class="dr-en"${r.enabled?' checked':''}><span class="track"></span><span class="knob"></span></label>
        <span>${open?'▾':'▸'}</span>
        <span style="width:16px;height:16px;color:${r.color||'#fff'}">${r.hide?'':iconSvg(r.shape,r.color)}</span>
        <span class="drnm">${esc(r.name||'(ไม่มีชื่อ)')}</span>
        <span class="drsum">${drSummary(r)}</span>
        ${r.navigable?'<span class="chip on" style="padding:1px 7px;font-size:10px">Auto-Path</span>':''}
        ${r.hide?'<span class="chip" style="padding:1px 7px;font-size:10px;color:var(--danger)">Hide</span>':''}
        <button class="btn dr-up" style="padding:2px 7px">▲</button>
        <button class="btn dr-dn" style="padding:2px 7px">▼</button>
        <button class="btn danger dr-del" style="padding:2px 7px">✕</button>
      </div>${body}</div>`;
  }).join('') : '<div class="group"><div class="row"><div class="rl"><div class="d">ยังไม่มีกฎแสดงผล กดปุ่มด้านบนเพื่อเพิ่มกฎใหม่</div></div></div></div>';

  $$('#drList .drrow').forEach(row=>{
    const i=+row.dataset.i, r=drules[i]; if(!r) return;
    row.querySelector('.drhead').onclick=e=>{ if(e.target.closest('input,button,select,label')) return; r._open=!r._open; renderDrules(); };
    row.querySelector('.dr-en').onchange=e=>{ r.enabled=e.target.checked; renderDrules(); saveDrules(); };
    row.querySelector('.dr-up').onclick=()=>{ if(i>0){ [drules[i-1],drules[i]]=[drules[i],drules[i-1]]; renderDrules(); saveDrules(); } };
    row.querySelector('.dr-dn').onclick=()=>{ if(i<drules.length-1){ [drules[i+1],drules[i]]=[drules[i],drules[i+1]]; renderDrules(); saveDrules(); } };
    row.querySelector('.dr-del').onclick=()=>{ drules.splice(i,1); renderDrules(); saveDrules(); };
    if(!r._open) return;
    row.querySelector('.dr-name').onchange=e=>{ r.name=e.target.value; saveDrules(); };
    row.querySelector('.dr-match').onchange=e=>{ r.match=e.target.value.split(',').map(s=>s.trim()).filter(Boolean); saveDrules(); };
    row.querySelector('.dr-mods').onchange=e=>{ r.mods=e.target.value.split(',').map(s=>s.trim()).filter(Boolean); saveDrules(); };
    row.querySelectorAll('.dr-cat').forEach(cb=>cb.onchange=()=>{ r.categories=[...row.querySelectorAll('.dr-cat:checked')].map(c=>c.dataset.cat); renderDrules(); saveDrules(); });
    row.querySelectorAll('.dr-cond').forEach(sel=>sel.onchange=()=>{ r[sel.dataset.f]=sel.value||null; saveDrules(); });
    row.querySelector('.dr-hide').onchange=e=>{ r.hide=e.target.checked; renderDrules(); saveDrules(); };
    const pk=row.querySelector('.iconpick');
    pk.onclick=()=>openIconPicker(pk,r.shape,n=>{ r.shape=n; renderDrules(); saveDrules(); });
    row.querySelector('.dr-color').onchange=e=>{ r.color=e.target.value; renderDrules(); saveDrules(); };
    row.querySelector('.dr-op').onchange=e=>{ r.opacity=(+e.target.value)/100; saveDrules(); };
    row.querySelector('.dr-size').onchange=e=>{ const v=parseFloat(e.target.value); if(!isNaN(v)){ r.size=v; saveDrules(); } };
    row.querySelector('.dr-label').onchange=e=>{ r.label=e.target.value; saveDrules(); };
    row.querySelector('.dr-nav').onchange=e=>{ r.navigable=e.target.checked; renderDrules(); saveDrules(); };
  });
}
$('#drAdd').onclick=()=>{ drules.push({enabled:true,name:'กฎใหม่',categories:[],match:[],shape:'Circle',color:'#2fd38c',opacity:1,size:5,navigable:true,_open:true}); renderDrules(); saveDrules(); };

let _pickEl=null, _pickEnts=[], _pickTiles=[], _pickQ='';
const lastSeg=s=>((s||'').split('/').pop()||'').replace(/@\d+$/,'').replace(/\.tdt$/i,'');
$('#drPick').onclick=async()=>{
  if(!_pickEl){
    _pickEl=document.createElement('div'); _pickEl.id='pickPop';
    _pickEl.innerHTML=`<div class="pickbox"><div class="pickhead"><input class="inp" id="pickSearch" style="flex:1" placeholder="ค้นหาชื่อเอนทิตี / tile path / monster mod..."><button class="btn" id="pickClose">ปิด</button></div><div class="picklist" id="pickList"></div></div>`;
    document.body.appendChild(_pickEl);
    _pickEl.querySelector('#pickClose').onclick=()=>_pickEl.classList.remove('open');
    _pickEl.onclick=e=>{ if(e.target===_pickEl) _pickEl.classList.remove('open'); };
    _pickEl.querySelector('#pickSearch').oninput=e=>{ _pickQ=e.target.value.toLowerCase(); renderPick(); };
  }
  _pickEl.classList.add('open'); _pickQ=''; _pickEl.querySelector('#pickSearch').value='';
  try{ _pickEnts=await getJSON('/entities?limit=1000')||[]; }catch(_){ _pickEnts=[]; }
  try{ const t=await getJSON('/api/tiles'); _pickTiles=(t&&t.tiles)||[]; }catch(_){ _pickTiles=[]; }
  renderPick();
};
function renderPick(){
  const items=[]; const seen=new Set();
  _pickEnts.forEach(e=>{ const k=e.category+'|'+e.metadata; if(seen.has(k))return; seen.add(k);
    if(_pickQ && !((e.metadata||'').toLowerCase().includes(_pickQ)||(e.name||'').toLowerCase().includes(_pickQ)))return;
    items.push({kind:'entity',cat:e.category,name:e.name||lastSeg(e.metadata),sub:e.metadata}); });
  _pickTiles.forEach(p=>{ if(_pickQ && !p.toLowerCase().includes(_pickQ))return; items.push({kind:'tile',cat:'Tile',name:lastSeg(p),sub:p}); });
  $('#pickList').innerHTML=items.slice(0,400).map((it,i)=>`<div class="pickrow" data-i="${i}"><span class="chip">${esc(it.cat)}</span><b>${esc(it.name)}</b><span class="mono" style="color:var(--ink-dim);font-size:11px;overflow:hidden;text-overflow:ellipsis">${esc(it.sub)}</span></div>`).join('')
    || '<div style="padding:20px;text-align:center;color:var(--ink-dim)">ไม่พบข้อมูลในแมพปัจจุบัน</div>';
  $$('#pickList .pickrow').forEach(row=>row.onclick=()=>{
    const it=items[+row.dataset.i]; if(!it)return;
    drules.unshift({enabled:true,name:it.name,categories:[it.cat],match:[lastSeg(it.sub)],shape:'Star',color:'#2fd38c',opacity:1,size:6,navigable:true,_open:true});
    renderDrules(); saveDrules(); _pickEl.classList.remove('open');
  });
}

function renderHidden(){
  $('#hideList').innerHTML = hidden.length ? hidden.map(p=>`<span class="chip on" data-p="${esc(p)}">${esc(p)} <b>&#10005;</b></span>`).join('')
    : '<span style="color:var(--ink-dim);font-size:12px">ไม่มีรายการที่ถูกซ่อน</span>';
  $$('#hideList .chip').forEach(c=>c.querySelector('b').onclick=()=>postHidden({remove:c.dataset.p}).then(loadFilters));
}
$('#hideAdd').onclick=()=>{ const p=$('#hidePattern').value.trim(); if(!p)return; $('#hidePattern').value=''; postHidden({add:p}).then(loadFilters); };

/* ── Landmarks Tab (/api/landmarks) ── */
let lmEntries=[], lmAreaOnly=true, lmQ='';
async function loadLandmarks(){
  try{ const r=await getJSON('/api/landmarks'); lmEntries=r.entries||[]; }catch(_){ lmEntries=[]; }
  const a=$('#lmArea'); if(a && !a.value) a.value=(state&&state.areaCode)||'';
  renderLandmarks();
}
async function postLandmarks(body){
  try{ const r=await fetch('/api/landmarks',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(body)}); const j=await r.json(); if(j&&j.entries) lmEntries=j.entries; flashSaved(); }catch(_){}
  renderLandmarks();
}
function renderLandmarks(){
  const host=$('#lmList'); if(!host) return;
  const area=(state&&state.areaCode)||'';
  const rows=lmEntries.filter(e=>{
    if(lmAreaOnly && e.area!=='*' && e.area!==area) return false;
    if(lmQ && !((e.area+' '+e.pattern+' '+(e.label||'')).toLowerCase().includes(lmQ))) return false;
    return true;
  });
  host.innerHTML = rows.length ? rows.map(e=>`<div class="row" data-area="${esc(e.area)}" data-pat="${esc(e.pattern)}">
    <span class="chip">${esc(e.suppressed?'hidden':e.source)}</span>
    <span class="mono" style="width:90px">${esc(e.area)}</span>
    <input class="inp lmlabel" style="width:190px" value="${esc(e.label||'')}" placeholder="ชื่อป้าย">
    <span class="mono" style="flex:1;color:var(--ink-dim);font-size:11.5px;overflow:hidden;text-overflow:ellipsis">${esc(e.pattern)}</span>
    <button class="btn danger lm-del">${e.suppressed?'กู้คืน':(e.source==='user'?'ลบ':'ซ่อน')}</button>
  </div>`).join('') : '<div class="row"><div class="rl"><div class="d">ไม่มีป้ายแลนด์มาร์กในเงื่อนไขนี้</div></div></div>';
  $$('#lmList .row[data-area]').forEach(row=>{
    const area=row.dataset.area, pat=row.dataset.pat, e=lmEntries.find(x=>x.area===area&&x.pattern===pat); if(!e) return;
    row.querySelector('.lmlabel').onchange=ev=>postLandmarks({set:{area,pattern:pat,label:ev.target.value}});
    row.querySelector('.lm-del').onclick=()=>{
      if(e.suppressed || e.source==='user') postLandmarks({remove:{area,pattern:pat}});
      else postLandmarks({set:{area,pattern:pat,label:null}});
    };
  });
}
$('#lmSearch').oninput=e=>{ lmQ=e.target.value.toLowerCase(); renderLandmarks(); };
$('#lmAreaOnly').onclick=()=>{ lmAreaOnly=!lmAreaOnly; $('#lmAreaOnly').classList.toggle('on',lmAreaOnly); renderLandmarks(); };
$('#lmAdd').onclick=()=>{
  const area=($('#lmArea').value||'').trim(), pat=($('#lmPat').value||'').trim(), label=($('#lmLabel').value||'').trim();
  if(!area||!pat||!label)return; $('#lmPat').value=''; $('#lmLabel').value='';
  postLandmarks({set:{area,pattern:pat,label}});
};
$('#lmExport').onclick=async()=>{
  try{ const txt=await (await fetch('/api/landmarks?export=1',{cache:'no-store'})).text();
    const a=document.createElement('a'); a.href=URL.createObjectURL(new Blob([txt],{type:'application/json'})); a.download='CustomLandmarks.json'; a.click(); }catch(_){}
};
$('#lmImport').onclick=()=>{
  const inp=document.createElement('input'); inp.type='file'; inp.accept='.json,application/json';
  inp.onchange=()=>{ const f=inp.files&&inp.files[0]; if(!f)return; const rd=new FileReader(); rd.onload=()=>{ try{ postLandmarks({import:JSON.parse(rd.result)}); }catch(_){} }; rd.readAsText(f); };
  inp.click();
};

/* ── Atlas Tab (/api/atlas, /api/atlas-highlight) ── */
let atlasOptsWired=false, atlasGroupsData=[];
const CATCOL={Boss:'#f26464',Mechanic:'#54a3ff',Influence:'#b388ff',Hidden:'#ff5db1',Citadel:'#e5b546',Castle:'#ef8752',Tower:'#2fd38c',Temple:'#d98a2b',Vaal:'#c0395a',Unique:'#c678dd',Merchant:'#5aa9e6',Map:'#9aa0ad',Type:'#d98a2b'};
async function loadAtlas(){
  $('#atlasStatus').textContent='กำลังอ่านข้อมูล...';
  if(!atlasOptsWired){
    atlasOptsWired=true;
    try{
      const s=await getJSON('/api/settings');
      $$('#atlasOpts [data-atset]').forEach(el=>{
        const k=el.dataset.atset;
        if(el.type==='checkbox'){ el.checked=!!s[k]; el.onchange=()=>saveSetting(k,el.checked); }
        else { el.value=s[k]; el.onchange=()=>saveSetting(k,parseFloat(el.value)); }
      });
      atlasGroupsData=Array.isArray(s.atlasGroups)?s.atlasGroups.map(g=>({name:g.name||'',color:g.color||'#2fd38c',maps:(g.maps||[]).slice()})):[];
      renderAtlasGroups();
    }catch(_){}
  }
  try{ atlasData=await getJSON('/api/atlas'); }catch(_){ atlasData={located:false}; }
  renderAtlas();
}
function renderAtlasGroups(){
  const box=$('#atlasGroups'); if(!box) return;
  box.innerHTML=atlasGroupsData.length ? atlasGroupsData.map((g,i)=>`<div class="row">
    <input class="inp" data-gi="${i}" data-gf="name" value="${esc(g.name)}" style="width:140px">
    <input type="color" data-gi="${i}" data-gf="color" value="${esc(g.color)}">
    <input class="inp" data-gi="${i}" data-gf="maps" value="${esc((g.maps||[]).join(', '))}" placeholder="รายชื่อแมพคั่นด้วยจุลภาค" style="flex:1">
    <button class="btn danger" data-gdel="${i}">ลบ</button>
  </div>`).join('') : '<div class="row"><div class="rl"><div class="d">ยังไม่มีกลุ่มสีแมพ</div></div></div>';
  box.querySelectorAll('[data-gf]').forEach(el=>{
    const i=+el.dataset.gi, f=el.dataset.gf;
    el.onchange=()=>{ if(f==='maps') atlasGroupsData[i].maps=el.value.split(',').map(x=>x.trim()).filter(Boolean); else atlasGroupsData[i][f]=el.value; saveSetting('atlasGroups',atlasGroupsData); };
  });
  box.querySelectorAll('[data-gdel]').forEach(b=>b.onclick=()=>{ atlasGroupsData.splice(+b.dataset.gdel,1); renderAtlasGroups(); saveSetting('atlasGroups',atlasGroupsData); });
}
$('#atlasGroupAdd').onclick=()=>{ atlasGroupsData.push({name:'New Group',color:'#2fd38c',maps:[]}); renderAtlasGroups(); saveSetting('atlasGroups',atlasGroupsData); };

function atlasFilterRows(d){
  const rows=[];
  (d.allKinds||[]).forEach(t=>rows.push({title:t.tag,count:t.count,group:'Kind',cat:t.tag}));
  (d.allDataTags||[]).forEach(t=>rows.push({title:t.tag,count:t.count,group:'Type',cat:'Type'}));
  (d.allTags||[]).forEach(t=>rows.push({title:t.tag,count:t.count,group:'Content',cat:/boss/i.test(t.tag)?'Boss':'Mechanic'}));
  (d.allMaps||[]).forEach(t=>rows.push({title:t.tag,count:t.count,group:'Map',cat:/citadel/i.test(t.tag)?'Citadel':(/tower/i.test(t.tag)?'Tower':'Map')}));
  return rows;
}
function renderAtlas(){
  const d=atlasData; if(!d) return;
  const nd=d.nodes;
  $('#atlasStatus').textContent=(nd&&nd.total)?`${nd.total} nodes · ${nd.hasContent} with content`:'เปิดหน้าต่าง Atlas ในเกมแล้วกดรีเฟรช';
  if(atlasHl===null){ atlasHl=new Set((d.highlightTags||[]).map(t=>t.toLowerCase())); atlasNav=new Set((d.navTags||[]).map(t=>t.toLowerCase())); atlasArrow=new Set((d.arrowTags||[]).map(t=>t.toLowerCase())); }
  const box=$('#atlasHlTable'); if(!box) return;
  let rows=atlasFilterRows(d);
  if(atlasGroup!=='all') rows=rows.filter(r=>r.group===atlasGroup);
  const flt=($('#atlasHlFilter').value||'').trim().toLowerCase();
  if(flt) rows=rows.filter(r=>r.title.toLowerCase().includes(flt)||r.cat.toLowerCase().includes(flt));
  if(atlasHlSelOnly) rows=rows.filter(r=>{const k=r.title.toLowerCase(); return atlasHl.has(k)||atlasNav.has(k)||atlasArrow.has(k);});
  box.innerHTML=rows.map(r=>{
    const k=r.title.toLowerCase(), trk=atlasHl.has(k), nav=atlasNav.has(k), arw=atlasArrow.has(k);
    return `<div class="row hlrow" data-tag="${esc(r.title)}" style="cursor:pointer;${(trk||nav||arw)?'background:var(--accent-dim)':''}">
      <span style="font-size:15px">${trk?'☑':'☐'}</span>
      <span class="hlnav" data-tag="${esc(r.title)}" style="cursor:pointer;color:${nav?'var(--accent)':'var(--ink-faint)'}">&#8674; Nav</span>
      <span class="hlarw" data-tag="${esc(r.title)}" style="cursor:pointer;color:${arw?'var(--amber)':'var(--ink-faint)'}">&#10148; Arrow</span>
      <span style="flex:1;font-weight:500">${esc(r.title)}</span>
      <span class="mono" style="color:var(--ink-dim)">${r.count}</span>
      <span class="chip">${esc(r.cat)}</span>
    </div>`;
  }).join('') || '<div class="row"><div class="rl"><div class="d">ไม่มีรายการที่ตรงเงื่อนไข</div></div></div>';

  $$('#atlasHlTable .hlnav').forEach(a=>a.onclick=e=>{ e.stopPropagation(); const k=a.dataset.tag.toLowerCase(); atlasNav.has(k)?atlasNav.delete(k):atlasNav.add(k); renderAtlas(); postAtlasHighlight(); });
  $$('#atlasHlTable .hlarw').forEach(a=>a.onclick=e=>{ e.stopPropagation(); const k=a.dataset.tag.toLowerCase(); atlasArrow.has(k)?atlasArrow.delete(k):atlasArrow.add(k); renderAtlas(); postAtlasHighlight(); });
  $$('#atlasHlTable .hlrow').forEach(r=>r.onclick=()=>{ const k=r.dataset.tag.toLowerCase(); atlasHl.has(k)?atlasHl.delete(k):atlasHl.add(k); renderAtlas(); postAtlasHighlight(); });

  const keys=new Set([...atlasHl,...atlasNav,...atlasArrow]);
  $('#atlasActive').innerHTML=keys.size?[...keys].map(k=>`<span class="chip on">${esc(k)}</span>`).join(''):'<span style="color:var(--ink-dim);font-size:12px">ยังไม่มีกฎ Atlas ที่เปิดใช้งาน</span>';
}
async function postAtlasHighlight(){
  const rows=atlasData?atlasFilterRows(atlasData):[];
  const rules=rows.filter(r=>{const k=r.title.toLowerCase(); return atlasHl.has(k)||atlasNav.has(k)||atlasArrow.has(k);})
    .map(r=>{const k=r.title.toLowerCase(); return {tag:r.title,color:(CATCOL[r.cat]||'#2fd38c'),track:atlasHl.has(k),nav:atlasNav.has(k),arrow:atlasArrow.has(k)};});
  // Retain saved targets absent from this character's current atlas (v0.19.3).
  const posted=new Set(rules.map(r=>r.tag.toLowerCase()));
  for(const k of new Set([...atlasHl,...atlasNav,...atlasArrow])){
    if(!posted.has(k)) rules.push({tag:k,track:atlasHl.has(k),nav:atlasNav.has(k),arrow:atlasArrow.has(k)});
  }
  try{ await fetch('/api/atlas-highlight',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({rules})}); flashSaved(); }catch(_){}
}
$('#atlasRefresh').onclick=loadAtlas;
$('#atlasHlClear').onclick=()=>{ atlasHl?.clear(); atlasNav?.clear(); atlasArrow?.clear(); renderAtlas(); postAtlasHighlight(); };
$('#atlasHlFilter').oninput=renderAtlas;
$('#atlasHlSelOnly').onclick=e=>{ atlasHlSelOnly=!atlasHlSelOnly; e.target.classList.toggle('on',atlasHlSelOnly); renderAtlas(); };
$$('[data-group]').forEach(b=>b.onclick=()=>{ atlasGroup=b.dataset.group; $$('[data-group]').forEach(x=>x.classList.toggle('on',x===b)); renderAtlas(); });
const ATLAS_PRESETS={
  castles:{m:r=>r.group==='Kind'&&r.title==='Castle',trk:1,nav:1,arw:1},
  citadels:{m:r=>r.cat==='Citadel'||/citadel/i.test(r.title),trk:1,nav:1,arw:1},
  deadly:{m:r=>/deadly/i.test(r.title),trk:1,nav:1,arw:0},
  bosses:{m:r=>/boss/i.test(r.title),trk:1,nav:0,arw:0},
  towers:{m:r=>r.cat==='Tower'||/tower/i.test(r.title),trk:1,nav:1,arw:0},
  uniques:{m:r=>r.cat==='Unique'||/unique/i.test(r.title),trk:1,nav:1,arw:0},
};
$$('#atlasPresets [data-preset]').forEach(b=>b.onclick=()=>{
  const p=ATLAS_PRESETS[b.dataset.preset]; if(!p||!atlasData)return;
  atlasFilterRows(atlasData).filter(p.m).forEach(r=>{ const k=r.title.toLowerCase(); if(p.trk)atlasHl.add(k); if(p.nav)atlasNav.add(k); if(p.arw)atlasArrow.add(k); });
  renderAtlas(); postAtlasHighlight();
});

/* ── Render Live /state ── */
function renderState(){
  const s=state; if(!s) return;
  const hp=Math.max(0,Math.min(100,s.hpPct||0)), mp=Math.max(0,Math.min(100,s.manaPct||0)), es=Math.max(0,Math.min(100,s.esPct||0));
  const esBox=$('#esBox'); if(esBox) esBox.style.display = (s.hasEs===false) ? 'none' : '';
$('#hpBar').style.width=hp+'%'; $('#mpBar').style.width=mp+'%'; $('#esBar').style.width=es+'%';
  $('#hpNum').textContent=hp.toFixed(0)+'%'; $('#mpNum').textContent=mp.toFixed(0)+'%'; $('#esNum').textContent=es.toFixed(0)+'%';

  const areaName=(s.areaName&&s.areaName!==s.areaCode)?s.areaName:(s.areaCode||'—');
  $('#areaChip').innerHTML=`โซน: <b>${esc(areaName)}</b>`;
  $('#kAreaName').textContent=areaName;
  $('#kAlvl').textContent=`${s.areaCode||'—'} · Act ${s.areaAct||0} (Lv.${s.areaLevel||0})`;
  $('#kFlask').textContent=(s.autoFlask?'ON':'OFF')+(s.flask?' · '+s.flask:'');
  // Auto-Flask toggle sync (header)
  const afToggle = $('#autoFlaskToggle');
  if (afToggle) afToggle.checked = !!s.autoFlask;
  $('#perfTxt').textContent=`FPS ${Math.round(s.fps||0)} · World ${(s.worldMs||0).toFixed(1)}ms`;

  $('#cEnt').textContent=s.entityCount||0;
  $('#cPoi').textContent=s.poiCount||0;
  $('#cMon').textContent=(s.counts&&s.counts.Monster)||0;
  $('#cLm').textContent=s.landmarkCount||0;

  const zn=$('#zoneNotesCard');
  if(zone && (zone.notes||'').trim()){
    zn.hidden=false;
    $('#zNoteTitle').textContent=zone.title||zone.name||areaName;
    $('#zNoteBody').textContent=zone.notes;
  } else { zn.hidden=true; }

  const mc=$('#monoCard'), ml=$('#monoList');
  const monos=(s.monoliths||[]).slice().sort((a,b)=>(b.bestEx||0)-(a.bestEx||0));
  if(monos.length){
    mc.hidden=false;
    ml.innerHTML=monos.map(m=>`<div class="row"><div class="rl"><div class="t">${esc(m.anchor||'?')} (${m.holes||0} holes)</div><div class="d">${(m.rewards||[]).slice(0,4).map(r=>`${r.name} (${Math.round(r.ex)}ex)`).join(', ')}</div></div><b style="color:var(--accent)">${Math.round(m.bestEx||0)} ex</b></div>`).join('');
  } else { mc.hidden=true; }
}

/* ── expedition planner tab ── */
let expData=null, expSettings=null, expWired=false;
async function pollExpedition(forceControls){
  try{
    expData = await getJSON('/api/expedition');
    if(!expSettings || forceControls){
      expSettings = JSON.parse(JSON.stringify(expData.settings || {}));
      renderExpeditionControls();
    }
    renderExpeditionLive();
  }catch(e){}
}
async function saveExpedition(payload){
  try{
    const r = await fetch('/api/expedition/settings',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(payload||expSettings)});
    const j = await r.json();
    if(j && j.settings){ expSettings = j.settings; }
    const el=$('#savedMsgExp'); if(el){ el.classList.add('show'); clearTimeout(el._t); el._t=setTimeout(()=>el.classList.remove('show'),1400); }
    pollExpedition(false);
  }catch(e){}
}
async function expAction(act){
  try{
    const r=await fetch('/api/expedition/action',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({action:act})});
    const j=await r.json();
    await pollExpedition(false);
    if(!j.ok && j.error) $('#expStatus').textContent=j.error;
  }catch(e){}
}
function renderExpeditionControls(){
  if(!expSettings || !expData) return;
  $$('[data-exp]').forEach(el=>{ el.checked = !!expSettings[el.dataset.exp]; });
  $$('[data-expc]').forEach(el=>{ if(expSettings[el.dataset.expc]) el.value = expSettings[el.dataset.expc]; });
  $$('[data-expn]').forEach(el=>{ const v=expSettings[el.dataset.expn]; if(v!==undefined) el.value = v; });
  $$('[data-exps]').forEach(el=>{ const v=expSettings[el.dataset.exps]; if(v!==undefined) el.value = v; });

  const present = new Set(expData.presentDangerKeys || []);
  const warns = new Set(expSettings.warnKeys || []);
  const dc = $('#expDangerChips');
  if(dc && expData.dangerCatalog){
    dc.innerHTML = expData.dangerCatalog.map(d=>{
      const on = warns.has(d.key);
      const here = present.has(d.key);
      const style = on ? 'border-color:#e05252;background:rgba(224,82,82,.22);color:#ffaaaa' : '';
      const dot = here ? '<span style="display:inline-block;width:7px;height:7px;border-radius:50%;background:#ff5555;margin-right:5px" title="Present in current area"></span>' : '';
      return '<button class="chip'+(on?' on':'')+'" data-warn="'+esc(d.key)+'" style="'+style+'">'+dot+esc(d.label)+'</button>';
    }).join('');
    $$('#expDangerChips [data-warn]').forEach(b=>b.onclick=()=>{
      const k=b.dataset.warn;
      const set=new Set(expSettings.warnKeys||[]);
      if(set.has(k)) set.delete(k); else set.add(k);
      expSettings.warnKeys=[...set];
      renderExpeditionControls();
      saveExpedition();
    });
  }

  const ut = $('#expUpsideTable');
  if(ut && expData.upsideCatalog){
    const rw = expSettings.remnantWeights || {};
    ut.innerHTML = expData.upsideCatalog.map(u=>{
      const cur = rw[u.key] || {multiplier:u.defMult, increase:u.defInc};
      return '<div style="display:flex;align-items:center;justify-content:space-between;gap:6px;padding:6px 8px;border:1px solid var(--border);border-radius:6px;font-size:12px">'
        +'<span>'+esc(u.label)+'</span>'
        +'<span style="display:flex;gap:4px;align-items:center">'
        +'<span style="opacity:.6">×</span><input class="numin" type="number" step="0.05" min="0" max="10" style="width:52px" data-rwk="'+esc(u.key)+'" data-rwf="multiplier" value="'+cur.multiplier+'">'
        +'<span style="opacity:.6">+</span><input class="numin" type="number" step="0.05" min="0" max="10" style="width:52px" data-rwk="'+esc(u.key)+'" data-rwf="increase" value="'+cur.increase+'">'
        +'</span></div>';
    }).join('');
    $$('#expUpsideTable [data-rwk]').forEach(inp=>inp.onchange=()=>{
      const k=inp.dataset.rwk, f=inp.dataset.rwf;
      expSettings.remnantWeights = expSettings.remnantWeights || {};
      expSettings.remnantWeights[k] = expSettings.remnantWeights[k] || {multiplier:1, increase:0};
      expSettings.remnantWeights[k][f] = parseFloat(inp.value)||0;
      saveExpedition();
    });
  }
}
function renderExpeditionLive(){
  const d = expData; if(!d) return;
  const st = $('#expStatus');
  if(!d.settings?.enabled) st.textContent = 'Planner disabled';
  else if(!d.hasEncounter) st.textContent = 'No expedition in area';
  else if(d.detonated) st.textContent = 'detonated';
  else st.textContent = (d.isLogbook ? 'Logbook · ' : 'Map · ') + d.searchState;

  const btnStart = $('#expStart'), btnStop = $('#expStop');
  if(btnStart){ btnStart.disabled = !!d.startBlockedReason; btnStart.title=d.startBlockedReason||''; }
  if(btnStop) btnStop.hidden = d.searchState !== 'searching';

  const present = new Set(d.presentDangerKeys || []);
  $$('#expDangerChips [data-warn]').forEach(b=>{
    const has = present.has(b.dataset.warn);
    b.style.boxShadow = has ? '0 0 0 1px rgba(255,100,100,.7)' : '';
  });

  const sum = $('#expSummary');
  if(sum){
    if(!d.hasEncounter){
      sum.innerHTML = '<span style="opacity:.65;font-size:12px">Enter a map or Logbook with an Expedition encounter to scan remnants and plan explosive placement.</span>';
    } else {
      const chip = (k,v,col)=>'<span class="chip" style="cursor:default'+(col?';color:'+col:'')+'">'+k+': <b>'+v+'</b></span>';
      sum.innerHTML =
        chip('Explosives', d.counterVerified ? d.remainingExplosives+'/'+d.totalExplosives : 'HUD count unavailable', '#ffd24d') +
        chip('Radius', Math.round(d.radiusGrid)+'g'+(d.radiusBonusPct?' (+'+d.radiusBonusPct+'%)':'')) +
        chip('Range', Math.round(d.rangeGrid)+'g'+(d.rangeBonusPct?' (+'+d.rangeBonusPct+'%)':'')) +
        chip('Remnants', d.remnantCount) +
        chip('Runic', d.runicCount, '#73a6ff') +
        chip('Chests', d.chestCount, '#e6c84d') +
        (d.monolithCount ? chip('Monoliths', d.monolithCount+' ('+Math.round(d.monolithTotalEx)+' ex)', '#66e066') : '') +
        (d.caveCount ? chip('Caves', d.caveCount, '#66e066') : '') +
        (d.bossCount ? chip('Boss', d.bossCount, '#ff7300') : '') +
        (d.warningCount ? chip('Avoid (Red X)', d.warningCount, '#ff6666') : '');
    }
  }

  const sw = $('#expStepsWrap'), tbl = $('#expStepsTbl'), hdr = $('#expScoreHdr');
  if(d.plan && d.plan.steps && d.plan.steps.length){
    sw.hidden = false;
    hdr.innerHTML = 'Best Score: <b style="color:#66e066">'+d.plan.totalScore.toFixed(2)+'</b>'
      + (d.plan.totalMonolithEx>0 ? ' · Captured Monoliths: <b style="color:#ffd24d">'+Math.round(d.plan.totalMonolithEx)+' ex</b>' : '')
      + ' · '+d.plan.iterations+' iters · '+(d.plan.elapsedMs/1000).toFixed(1)+'s'
      + (d.plan.warningsHit>0 ? ' · <b style="color:#ff6666">WARNING: '+d.plan.warningsHit+' avoided remnant(s) hit</b>' : ' · <span style="color:#66e066">0 warnings hit</span>');
    tbl.innerHTML = '<tr style="border-bottom:1px solid var(--border);opacity:.7;text-align:left"><th>#</th><th>Grid</th><th>+Score</th><th>Running</th><th>+Rem</th><th>+Loot</th><th>Warn</th><th>High-Value Capture</th></tr>'
      + d.plan.steps.map(s=>'<tr style="border-bottom:1px solid rgba(255,255,255,.05)">'
        +'<td style="padding:3px 6px;color:#ffd24d">#'+s.index+'</td>'
        +'<td style="padding:3px 6px">('+s.x+','+s.y+')</td>'
        +'<td style="padding:3px 6px;color:#66e066">+'+s.scoreDiff.toFixed(2)+'</td>'
        +'<td style="padding:3px 6px">'+s.runningScore.toFixed(2)+'</td>'
        +'<td style="padding:3px 6px">'+(s.newRemnants||'-')+'</td>'
        +'<td style="padding:3px 6px">'+(s.newLoot||'-')+'</td>'
        +'<td style="padding:3px 6px;color:'+(s.warnings?'#ff5555':'inherit')+'">'+(s.warnings||'-')+'</td>'
        +'<td style="padding:3px 6px;color:#ffd24d">'+esc(s.note||'')+'</td></tr>').join('');
  } else { sw.hidden = true; }

  const rw = $('#expRemnantsWrap'), rl = $('#expRemnantsList');
  if(d.remnants && d.remnants.length){
    rw.hidden = false;
    rl.innerHTML = d.remnants.map(r=>{
      const bad = !!r.warning;
      const bdr = bad ? 'border-color:#e05252;background:rgba(224,82,82,.10)' : '';
      return '<div style="padding:6px 8px;border:1px solid var(--border);border-radius:6px;'+bdr+'">'
        +'<div style="display:flex;justify-content:space-between;margin-bottom:2px"><span style="opacity:.7">('+r.x+','+r.y+')</span>'
        +(bad ? '<b style="color:#ff6666">X '+esc(r.warning)+'</b>' : '<span style="color:#66e066">Safe</span>')+'</div>'
        +'<div style="opacity:.85;line-height:1.35">'+r.mods.map(m=>'<span style="color:'+(m.startsWith('-')?'#f28b82':'#81c995')+'">'+esc(m)+'</span>').join(' · ')+'</div></div>';
    }).join('');
  } else { rw.hidden = true; }
}
function wireExpedition(){
  if(expWired) return; expWired=true;
  $('#expStart')?.addEventListener('click',()=>expAction('start'));
  $('#expStop')?.addEventListener('click',()=>expAction('stop'));
  $('#expClear')?.addEventListener('click',()=>expAction('clear'));
  $('#expReset')?.addEventListener('click',()=>saveExpedition({resetDefaults:true}).then(()=>pollExpedition(true)));
  $$('[data-exp]').forEach(el=>el.addEventListener('change',()=>{ if(!expSettings)return; expSettings[el.dataset.exp]=el.checked; saveExpedition(); }));
  $$('[data-expc]').forEach(el=>el.addEventListener('change',()=>{ if(!expSettings)return; expSettings[el.dataset.expc]=el.value; saveExpedition(); }));
  $$('[data-expn]').forEach(el=>el.addEventListener('change',()=>{ if(!expSettings)return; expSettings[el.dataset.expn]=parseFloat(el.value)||0; saveExpedition(); }));
  $$('[data-exps]').forEach(el=>el.addEventListener('change',()=>{ if(!expSettings)return; expSettings[el.dataset.exps]=el.value; saveExpedition(); }));
}

wireSettings(); wireHpBars(); wireTerrain(); wireGround(); wireHover(); wireStashValue(); wireMono(); wireExchange(); wireExpedition();
loadIcons().then(()=>{ loadSettings(); refreshNavAndWorld(); });
tick(); setInterval(tick, 1000);
</script>
</body>
</html>
""";
}