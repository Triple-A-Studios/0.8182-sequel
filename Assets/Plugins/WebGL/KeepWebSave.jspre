// Keeps a web player's save across uploads of the game (Cloud save Pass 1).
//
// Unity keeps PlayerPrefs, and with them the signed-in session, in /idbfs/<hash of the page's folder>. itch.io serves
// every upload from a new folder, so without this each update starts from an empty save. The copy has to happen here:
// Unity reads PlayerPrefs before any C# runs, but creates the new folder first, which is the moment hooked below.
// Only folders holding this game's marker (written by WebSaveMarker.cs) are read: the browser storage is shared with
// every other game on the same origin.
Module['preRun'] = Module['preRun'] || [];
Module['preRun'].push(function () {
  var MARKER = 'opoint8182.save';
  var originalMkdir = FS.mkdir;

  function carryInto(folder) {
    var best = null;
    var bestStamp = -1;

    FS.readdir('/idbfs').forEach(function (name) {
      var other = '/idbfs/' + name;
      if (name === '.' || name === '..' || other === folder) return;

      var stamp;
      try {
        stamp = parseFloat(FS.readFile(other + '/' + MARKER, { encoding: 'utf8' }));
        FS.stat(other + '/PlayerPrefs');
      } catch (e) {
        return; // not one of ours, or nothing saved there
      }

      if (stamp > bestStamp) {
        best = other;
        bestStamp = stamp;
      }
    });

    if (!best) return;

    FS.writeFile(folder + '/PlayerPrefs', FS.readFile(best + '/PlayerPrefs'));
    FS.writeFile(folder + '/' + MARKER, FS.readFile(best + '/' + MARKER));
  }

  FS.mkdir = function (path) {
    var result = originalMkdir.apply(FS, arguments);
    var folder = String(path).replace(/\/+$/, '');

    if (/^\/idbfs\/[0-9a-f]{32}$/.test(folder)) {
      try {
        carryInto(folder);
      } catch (e) {
        console.warn('Could not carry the earlier save over: ' + e);
      }
    }

    return result;
  };
});
