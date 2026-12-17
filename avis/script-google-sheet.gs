/* Reçoit les avis de avis.html et les ajoute dans l'onglet « Avis ».
   À coller dans Extensions > Apps Script, depuis le Google Sheet. */

/**
 * Limite les droits du script à ce Google Sheet, pas au reste du Drive.
 * @OnlyCurrentDoc
 */
const NOTES = ['globale', 'commandes', 'transformation', 'graphismes', 'lisibilite', 'son'];
const TEXTES = ['mode', 'comprehension', 'difficulte', 'forme', 'biome', 'epreuve', 'rejouer', 'moment', 'changer', 'bug', 'pseudo'];

function doPost(e) {
  const verrou = LockService.getScriptLock();
  try {
    verrou.waitLock(20000);
    const avis = JSON.parse(e.postData.contents);
    const note = cle => { const n = Number(avis[cle]); return Number.isInteger(n) && n >= 1 && n <= 5 ? n : ''; };
    if (!note('globale')) return reponse({ok: false, erreur: 'note globale manquante'});

    // Un avis renvoyé après une coupure réseau n'est pas compté deux fois.
    const cache = CacheService.getScriptCache();
    const id = 'avis-' + String(avis.id || '').slice(0, 60);
    if (avis.id && cache.get(id)) return reponse({ok: true});

    // L'apostrophe force Google Sheets à garder du texte (jamais une formule).
    const texte = cle => { const t = String(avis[cle] || '').trim().slice(0, 600); return t ? "'" + t : ''; };
    SpreadsheetApp.getActiveSpreadsheet().getSheetByName('Avis')
      .appendRow([new Date(), ...NOTES.map(note), ...TEXTES.map(texte)]);
    if (avis.id) cache.put(id, '1', 21600);
    return reponse({ok: true});
  } catch (err) {
    return reponse({ok: false, erreur: String(err)});
  } finally {
    verrou.releaseLock();
  }
}

// Ouvrir l'adresse dans un navigateur affiche ce message : pratique pour vérifier.
function doGet() {
  return ContentService.createTextOutput('Origami : la réception des avis fonctionne.');
}

function reponse(objet) {
  return ContentService.createTextOutput(JSON.stringify(objet)).setMimeType(ContentService.MimeType.JSON);
}
