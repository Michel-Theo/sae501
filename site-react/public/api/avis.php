<?php
// Avis des joueurs sur Course d'Origami.
//   GET                       → { avis: [{ id, nom, note, texte, date }], total, moyenne, notes: {1..5} }
//   POST { nom, note, texte } → { ok: true, avis }      (publié tout de suite)
//   POST { action: "verifier", cle }      → { ok: true } si la clé est bonne (connexion de la page admin/)
//   POST { action: "supprimer", id, cle } → { ok: true } (modération : clé dans config.php, sur le serveur seulement)
// Les données sont dans data/avis.json (dossier interdit au web par data/.htaccess).
// Anti-spam : champ piège « site » invisible, pas de liens, 1 avis toutes les 2 min et 3 par jour par adresse IP
// (on ne garde de l'IP qu'une empreinte salée, jamais l'adresse elle-même).

header('Content-Type: application/json; charset=utf-8');
header('Cache-Control: no-store');

const DATA_DIR = __DIR__ . '/data';
const AVIS_FILE = DATA_DIR . '/avis.json';
const LIMITES_FILE = DATA_DIR . '/limites.json';
$config = is_file(__DIR__ . '/config.php') ? require __DIR__ . '/config.php' : [];
$CLE = $config['cle'] ?? '';
$SEL = $config['sel'] ?? 'origami';

function reply($data, int $code = 200): void
{
    http_response_code($code);
    echo json_encode($data, JSON_UNESCAPED_UNICODE);
    exit;
}
function readJson(string $file, $default)
{
    if (!is_file($file)) return $default;
    $data = json_decode(file_get_contents($file), true);
    return is_array($data) ? $data : $default;
}
// écriture atomique + verrou : deux avis envoyés en même temps ne s'écrasent pas
function updateJson(string $file, $default, callable $change)
{
    $fp = @fopen($file, 'c+');
    if (!$fp) reply(['erreur' => "Le serveur ne peut pas enregistrer l'avis pour le moment."], 500);
    flock($fp, LOCK_EX);
    $raw = stream_get_contents($fp);
    $data = $raw ? (json_decode($raw, true) ?? $default) : $default;
    [$data, $result] = $change($data);
    ftruncate($fp, 0);
    rewind($fp);
    fwrite($fp, json_encode($data, JSON_UNESCAPED_UNICODE | JSON_PRETTY_PRINT));
    fflush($fp);
    flock($fp, LOCK_UN);
    fclose($fp);
    return $result;
}
function publicAvis(array $a): array
{
    return ['id' => $a['id'], 'nom' => $a['nom'], 'note' => $a['note'], 'texte' => $a['texte'], 'date' => $a['date']];
}
function longueur(string $s): int
{
    return mb_strlen($s, 'UTF-8');
}

$method = $_SERVER['REQUEST_METHOD'];

if ($method === 'GET') {
    $avis = readJson(AVIS_FILE, []);
    $notes = [1 => 0, 2 => 0, 3 => 0, 4 => 0, 5 => 0];
    foreach ($avis as $a) $notes[$a['note']]++;
    $total = count($avis);
    reply([
        'avis' => array_map('publicAvis', array_reverse($avis)),
        'total' => $total,
        'moyenne' => $total ? round(array_sum(array_column($avis, 'note')) / $total, 1) : null,
        'notes' => $notes,
    ]);
}

if ($method !== 'POST') reply(['erreur' => 'Méthode non autorisée.'], 405);

$body = json_decode(file_get_contents('php://input'), true);
if (!is_array($body)) reply(['erreur' => 'Requête invalide.'], 400);

// modération (page admin/)
if (($body['action'] ?? '') === 'verifier') {
    if (!$CLE || !hash_equals($CLE, (string)($body['cle'] ?? ''))) reply(['erreur' => 'Clé incorrecte.'], 403);
    reply(['ok' => true]);
}
if (($body['action'] ?? '') === 'supprimer') {
    if (!$CLE || !hash_equals($CLE, (string)($body['cle'] ?? ''))) reply(['erreur' => 'Clé incorrecte.'], 403);
    $id = (string)($body['id'] ?? '');
    $ok = updateJson(AVIS_FILE, [], function ($avis) use ($id) {
        $reste = array_values(array_filter($avis, fn($a) => $a['id'] !== $id));
        return [$reste, count($reste) !== count($avis)];
    });
    reply($ok ? ['ok' => true] : ['erreur' => 'Avis introuvable.'], $ok ? 200 : 404);
}

// nouvel avis
if (!empty($body['site'])) reply(['ok' => true]); // champ piège rempli : robot, on fait semblant d'accepter
$nom = trim(preg_replace('/\s+/u', ' ', (string)($body['nom'] ?? '')));
$texte = trim(preg_replace("/[ \t]+/u", ' ', preg_replace("/\R{3,}/u", "\n\n", (string)($body['texte'] ?? ''))));
$note = filter_var($body['note'] ?? null, FILTER_VALIDATE_INT, ['options' => ['min_range' => 1, 'max_range' => 5]]);

if (longueur($nom) < 2 || longueur($nom) > 24) reply(['erreur' => 'Ton pseudo doit faire entre 2 et 24 caractères.'], 400);
if ($note === false) reply(['erreur' => 'Choisis une note de 1 à 5 étoiles.'], 400);
if (longueur($texte) < 10 || longueur($texte) > 600) reply(['erreur' => 'Ton avis doit faire entre 10 et 600 caractères.'], 400);
if (preg_match('~https?://|www\.|\.(com|net|org|fr|ru|xyz|io)\b~i', $nom . ' ' . $texte)) reply(['erreur' => 'Les liens ne sont pas autorisés dans les avis.'], 400);

$empreinte = hash('sha256', $SEL . ($_SERVER['REMOTE_ADDR'] ?? ''));
$maintenant = time();
$attente = updateJson(LIMITES_FILE, [], function ($limites) use ($empreinte, $maintenant) {
    $limites = array_filter(array_map(fn($l) => array_values(array_filter($l, fn($t) => $t > $maintenant - 86400)), $limites));
    $mien = $limites[$empreinte] ?? [];
    if ($mien && max($mien) > $maintenant - 120) return [$limites, 'Merci ! Attends deux minutes avant de poster un autre avis.'];
    if (count($mien) >= 3) return [$limites, "Tu as déjà posté 3 avis aujourd'hui, reviens demain !"];
    $limites[$empreinte] = [...$mien, $maintenant];
    return [$limites, null];
});
if ($attente) reply(['erreur' => $attente], 429);

$nouvel = ['id' => bin2hex(random_bytes(6)), 'nom' => $nom, 'note' => $note, 'texte' => $texte, 'date' => date('c', $maintenant), 'ip' => substr($empreinte, 0, 16)];
updateJson(AVIS_FILE, [], fn($avis) => [[...$avis, $nouvel], null]);
reply(['ok' => true, 'avis' => publicAvis($nouvel)]);
