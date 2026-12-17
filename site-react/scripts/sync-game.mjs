// Copie le vrai jeu (github.com/leocharlet/course-origami) dans public/game/ et ajoute un mode « vitrine »
// utilisé par le site : ?vitrine lance tout seul une course entre deux bots (J1 orange, J2 bleu), sans menu
// ni son, et recommence à la fin. ?biome=fire|water|wind fait commencer la course par ce biome et la relance
// quand le joueur 1 en sort.
// ?vitrine&fond : seulement l'écran titre animé du jeu (le parcours qui défile, sans joueurs ni interface),
// en une seule vue 1280×352 au lieu de l'écran scindé. Avec &biome=…, l'écran titre boucle sur ce biome.
// ?vitrine&solo : la course de bots, seulement la vue du joueur 1 (1280×352), sans l'interface. Sert de fond au header.
// Usage : npm run sync-game   (à relancer quand le jeu est mis à jour)
import { execFileSync } from 'node:child_process'
import { cpSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'

const REPO = 'https://github.com/leocharlet/course-origami.git'
const OUT = new URL('../public/game/', import.meta.url).pathname.replace(/^\/([A-Za-z]:)/, '$1')

const tmp = mkdtempSync(join(tmpdir(), 'course-origami-'))
try {
  execFileSync('git', ['clone', '--depth', '1', REPO, tmp], { stdio: 'inherit' })
  rmSync(OUT, { recursive: true, force: true })
  cpSync(join(tmp, 'assets'), join(OUT, 'assets'), { recursive: true })
  let html = readFileSync(join(tmp, 'index.html'), 'utf8')

  const VITRINE_CSS = '.vitrine,.vitrine body{background:#140b09;overflow:hidden}.vitrine body{padding:0!important}'
    + '.vitrine body>*:not(#stage),.vitrine #stage>*:not(#c){display:none!important}'
    + '.vitrine #stage{position:fixed!important;inset:0!important;margin:0!important;max-width:none!important;max-height:none!important;width:100vw!important;height:100vh!important;border:0!important;border-radius:0!important;box-shadow:none!important;aspect-ratio:auto!important}'
    + '.vitrine #c{position:absolute;inset:0;width:100%!important;height:100%!important;display:block}'

  const patches = [
    ['"use strict";', `"use strict";
// ---------- mode vitrine (ajouté par le site de présentation) ----------
const VITRINE=/[?&]vitrine/.test(location.search),FOND=VITRINE&&/[?&]fond/.test(location.search),SOLO=VITRINE&&/[?&]solo/.test(location.search),VBIOME=(location.search.match(/[?&]biome=(fire|water|wind)/)||[])[1];
const vOrder=o=>VBIOME?[VBIOME,...o.filter(b=>b!==VBIOME)]:o;
if(SOLO)window.__SKIP=Object.assign(window.__SKIP||{},{hud:true}); // l'interface serait rognée par le recadrage du site
if(VITRINE){document.documentElement.classList.add('vitrine');const st=document.createElement('style');st.textContent=${JSON.stringify(VITRINE_CSS)};document.head.append(st)}`],
    // les deux bots gardent les couleurs J1 / J2
    ["col:bot?PCOL[2]:PCOL[i],skin:bot?'BOT':'J'+(i+1)", "col:bot&&!VITRINE?PCOL[2]:PCOL[i],skin:bot&&!VITRINE?'BOT':'J'+(i+1)"],
    ["name:bot?'BOT':'JOUEUR '+(i+1)", "name:bot&&!VITRINE?'BOT':'JOUEUR '+(i+1)"],
    // pas de son en vitrine
    ["function start(){if(!READY)return;audioInit();if(AU.ctx&&AU.ctx.state==='suspended')AU.ctx.resume();AU.on=true;",
      "function start(){if(!READY)return;if(!VITRINE){audioInit();if(AU.ctx&&AU.ctx.state==='suspended')AU.ctx.resume();AU.on=true}"],
    ["C=buildCourse((Math.random()*1e9)|0,shuffle(['fire','water','wind'],Math.random));",
      "C=buildCourse((Math.random()*1e9)|0,vOrder(shuffle(['fire','water','wind'],Math.random)));"],
    ['S.players=[makePlayer(0,false),makePlayer(1,S.mode===1)]', 'S.players=[makePlayer(0,VITRINE),makePlayer(1,VITRINE||S.mode===1)]'],
    ["S.phase='count';S.count=3;", "S.phase='count';S.count=VITRINE?1:3;"],
    // fin de course : on relance au lieu d'afficher les résultats
    ["function showResults(){if(S.phase==='results'||S.phase==='name')return;", "function showResults(){if(VITRINE){start();return}if(S.phase==='results'||S.phase==='name')return;"],
    // avec ?biome : on relance quand le joueur 1 sort du premier biome
    ["else if(S.phase==='run'){stepPlayers(sdt);watchQ(dt);", "else if(S.phase==='run'){stepPlayers(sdt);watchQ(dt);if(VITRINE&&VBIOME&&S.players[0].x>C.biomes[0].x1){start();return}"],
    // démarrage automatique dès que les images sont chargées (sauf en mode fond : on reste sur l'écran titre animé)
    ["const ready=()=>{if(READY)return;READY=true;", "const ready=()=>{if(READY)return;READY=true;if(VITRINE&&!FOND)setTimeout(start,0);"],
    // mode fond : une seule vue, canvas à la hauteur d'une vue, rendu 1,5× plus fin
    ["function drawViewStatic(p){p.parts.length=0;for(let v=0;v<2;v++){", "function drawViewStatic(p){p.parts.length=0;for(let v=0;v<(FOND?1:2);v++){"],
    ["ctx.fillStyle='#140b09';ctx.fillRect(0,VH,W,BAND)}", "if(!FOND){ctx.fillStyle='#140b09';ctx.fillRect(0,VH,W,BAND)}}"],
    ["Object.assign(Q,QL[l]);cv.width=Math.round(1280*Q.scale);cv.height=Math.round(720*Q.scale);", "Object.assign(Q,QL[l]);if(FOND||SOLO)Q.scale*=1.5;cv.width=Math.round(1280*Q.scale);cv.height=Math.round((FOND||SOLO?VH:720)*Q.scale);"],
    // mode solo : pas de textes flottants (« SANS FAUTE », « CHECKPOINT »…) qui passeraient sous le titre du site
    ["function pop(p,t,c,big){", "function pop(p,t,c,big){if(SOLO)return;"],
    // mode solo : ni jauge de souffle, ni alerte de rafale, ni rappel de forme, qui passeraient sous le titre du site
    ["function fuelBar(p,x,y){", "function fuelBar(p,x,y){if(SOLO)return;"],
    ["function gustWarn(t){", "function gustWarn(t){if(SOLO)return;"],
    ["function formCallout(p){", "function formCallout(p){if(SOLO)return;"],
    // mode solo : on ne dessine que la vue du joueur 1
    ["drawView(S.players[0],0);progressBand();drawView(S.players[1],VH+BAND);", "drawView(S.players[0],0);if(!SOLO){progressBand();drawView(S.players[1],VH+BAND)}"],
    // écran titre : le parcours commence par le biome demandé et la caméra boucle dessus
    ["let C=buildCourse(7,['fire','water','wind']);", "let C=buildCourse(7,vOrder(['fire','water','wind']));"],
    ["S.demo.camX+=dt*240;if(S.demo.camX>C.finish)S.demo.camX=300;", "S.demo.camX+=dt*240;if(S.demo.camX>(VBIOME?C.biomes[0].x1:C.finish))S.demo.camX=300;"],
  ]
  for (const [from, to] of patches) {
    const n = html.split(from).length - 1
    if (n !== 1) throw new Error(`Patch vitrine : texte trouvé ${n} fois au lieu d'une (le jeu a changé ?) :\n${from}`)
    html = html.replace(from, () => to)
  }
  writeFileSync(join(OUT, 'index.html'), html)
  console.log('Jeu copié dans public/game/ avec le mode vitrine.')
} finally {
  rmSync(tmp, { recursive: true, force: true })
}
