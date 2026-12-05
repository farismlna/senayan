// Fungsi JavaScript untuk build WebGL (dipanggil dari WebFocus.cs).
mergeInto(LibraryManager.library, {
  // Arahkan fokus keyboard ke canvas game, supaya Spasi langsung terbaca
  // (juga saat game berada di dalam iframe itch.io).
  FocusGameCanvas: function () {
    window.focus();
    var canvas = document.querySelector('#unity-canvas');
    if (canvas) canvas.focus();
  }
});
