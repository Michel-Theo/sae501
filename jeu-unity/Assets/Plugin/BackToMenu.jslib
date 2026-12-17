mergeInto(LibraryManager.library, {
  BackToMenu: function() {
    // retour au menu de la borne Anatidae ; en ligne (hors borne), on reste sur le jeu
    var h = window.location.hostname;
    if (h === "localhost" || h === "127.0.0.1") window.location.href = "http://localhost:3000";
  }
});
