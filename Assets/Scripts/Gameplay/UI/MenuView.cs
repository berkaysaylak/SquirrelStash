using UnityEngine;

namespace SquirrelStash.Gameplay
{
    // Magaza ve ayarlar pencereleri.
    public sealed partial class GameHud
    {
        private int _resetStep;
        private bool _credits;

        private void DrawSettings()
        {
            var settings = _game.Settings.Settings;
            var inLevel = _game.State != GameState.Menu;
            DrawWindow(470, T("settings"), out var top);

            var master = VolumeRow(top + 46, T("master"), settings.masterVolume);
            var sfx = VolumeRow(top + 98, T("sfx"), settings.sfxVolume);
            var bgm = VolumeRow(top + 150, T("bgm"), settings.bgmVolume);
            if (master != settings.masterVolume || sfx != settings.sfxVolume || bgm != settings.bgmVolume)
                _game.Settings.SetVolumes(master, sfx, bgm);

            if (Ui.Button(new Rect(80, top + 206, 240, 40), T("language"), Ui.Orange))
                _game.Settings.SetLanguage(_game.Loc.Language == "tr" ? "en" : "tr");

            // Sifirlama cift onay ister.
            var reset = _resetStep == 0 ? "reset" : _resetStep == 1 ? "reset_confirm" : "reset_final";
            if (Ui.Button(new Rect(80, top + 254, 240, 40), T(reset), Ui.Wood, 15) && ++_resetStep == 3)
                _game.ResetProgress();

            if (Ui.Button(new Rect(80, top + 302, 240, 40), T("credits"), Ui.Wood, 15)) _credits = !_credits;
            if (_credits) Ui.Label(new Rect(50, top + 342, 300, 26), T("credits_text", Application.version), 11, Ui.Ink);

            if (inLevel && Ui.Button(new Rect(80, top + 370, 240, 40), T("menu"), Ui.Orange)) _game.OpenMenu();
            if (Ui.Button(new Rect(110, top + 418, 180, 40), T("close"), Ui.Green))
            {
                _game.Settings.Persist();
                _resetStep = 0;
                _credits = false;
                _game.Paused = false;
            }
        }

        private float VolumeRow(float y, string label, float value)
        {
            Ui.Label(new Rect(80, y, 240, 22), label + "  " + Mathf.RoundToInt(value * 100) + "%", 15, Ui.Ink);
            return Ui.Slider(new Rect(90, y + 24, 220, 22), value);
        }
    }
}
