#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Sagittaras.Persistence.Unity;
using UnityEngine;

namespace Sagittaras.Persistence.Samples.SaveSlots
{
    /// <summary>
    ///     Boots the persistence of the demo and draws its panel.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Two managers share the default storage. The game manager keeps the player and the progress in one of
    ///         three slots the panel switches between; the preferences manager keeps the settings in a slot of their
    ///         own, so switching between the game slots never touches them.
    ///     </para>
    ///     <para>
    ///         Both write JSON files into <see cref="UnityPersistence.SavesDirectory"/> - open
    ///         <b>Tools → Sagittaras → Save Inspector</b> to watch them change while the demo runs.
    ///     </para>
    /// </remarks>
    public sealed class PersistenceDemo : MonoBehaviour
    {
        /// <summary>
        ///     Slot the settings are kept in.
        /// </summary>
        public const string SettingsSlot = "demo-settings";

        /// <summary>
        ///     Slots the player picks a playthrough from.
        /// </summary>
        public static readonly IReadOnlyList<string> GameSlots = new[] { "demo-1", "demo-2", "demo-3" };

        /// <summary>
        ///     Width of the panel at the reference resolution of 720 pixels in height.
        /// </summary>
        private const float PanelWidth = 380f;

        private static readonly string[] Difficulties = Enum.GetNames(typeof(DemoDifficulty));

        [SerializeField]
        private DemoPlayer? _player;

        private ISaveManager? _game;

        private ISaveManager? _preferences;

        private AutoSave? _gameAutoSave;

        private AutoSave? _preferencesAutoSave;

        private IReadOnlyList<SaveSlotInfo> _slots = Array.Empty<SaveSlotInfo>();

        private string _status = "";

        private Vector2 _scroll;

        private GUIStyle? _title;

        private GUIStyle? _heading;

        private GUIStyle? _note;

        /// <summary>
        ///     The player of the scene.
        /// </summary>
        public DemoPlayer Player => _player != null ? _player : throw new InvalidOperationException("The demo has no player assigned.");

        /// <summary>
        ///     Progress of the current playthrough.
        /// </summary>
        public DemoProgress Progress { get; } = new();

        /// <summary>
        ///     Settings shared by every slot.
        /// </summary>
        public DemoSettings Settings { get; } = new();

        /// <summary>
        ///     Slot of the current playthrough.
        /// </summary>
        public string CurrentSlot { get; private set; } = GameSlots[0];

        private ISaveManager Game => _game ?? throw new InvalidOperationException("The demo has not booted yet.");

        private void Awake()
        {
            // Boot once. The resolver of a component guards against a destroyed one, which Unity does not report
            // as a C# null - a destroyed player is skipped instead of being read.
            _game = UnityPersistence.CreateBuilder()
                .Register(() => _player != null ? _player : null)
                .Register(() => Progress)
                .Build();

            _preferences = UnityPersistence.CreateBuilder()
                .Register(() => Settings)
                .Build();

            // Save whenever the application may be about to go away - the game into its current slot once that
            // slot has been saved (SelectSlot decides), the settings only on quit.
            _gameAutoSave = AutoSave.Attach(_game, null);
            _preferencesAutoSave = AutoSave.Attach(_preferences, SettingsSlot, AutoSaveTriggers.Quit);

            _preferences.Load(SettingsSlot);
            SelectSlot(CurrentSlot);
        }

        private void OnDestroy()
        {
            if (_gameAutoSave != null)
            {
                _gameAutoSave.Detach();
            }

            if (_preferencesAutoSave != null)
            {
                _preferencesAutoSave.Detach();
            }
        }

        private void Update()
        {
            Progress.PlayTime += Time.unscaledDeltaTime;
        }

        /// <summary>
        ///     Switches to a slot and loads it - a slot holding nothing starts a new game.
        /// </summary>
        /// <remarks>
        ///     The auto save follows the slot only when it holds a save. A new game is not written until it is saved
        ///     by hand - otherwise merely looking at an empty slot would fill it on the next loss of focus.
        /// </remarks>
        /// <param name="slot">Slot to switch to.</param>
        public void SelectSlot(string slot)
        {
            CurrentSlot = slot;
            bool found = Game.Load(slot);
            FollowWithAutoSave(found ? slot : null);

            _status = found ? $"Loaded {slot}." : $"{slot} is empty - a new game starts, saved once you save it.";
            RefreshSlots();
        }

        /// <summary>
        ///     Saves the current playthrough into its slot, which the auto save follows from then on.
        /// </summary>
        public void SaveCurrentSlot()
        {
            Game.Save(CurrentSlot);
            FollowWithAutoSave(CurrentSlot);

            _status = $"Saved {CurrentSlot} at {DateTime.Now:T}.";
            RefreshSlots();
        }

        /// <summary>
        ///     Deletes the slot of the current playthrough and starts a new game in it.
        /// </summary>
        /// <remarks>
        ///     The auto save stops following the slot first. Left on it, the next pause or loss of focus would write
        ///     the new game straight back, and the deleted save would seem to come back with its values reset.
        /// </remarks>
        public void DeleteCurrentSlot()
        {
            FollowWithAutoSave(null);
            Game.Delete(CurrentSlot);
            Game.Load(CurrentSlot);

            _status = $"Deleted {CurrentSlot} - a new game starts, saved once you save it.";
            RefreshSlots();
        }

        /// <summary>
        ///     Points the auto save of the game at a slot, or keeps it idle.
        /// </summary>
        /// <param name="slot">Slot the auto save writes into, or null to keep it idle.</param>
        private void FollowWithAutoSave(string? slot)
        {
            if (_gameAutoSave != null)
            {
                _gameAutoSave.Slot = slot;
            }
        }

        /// <summary>
        ///     Saves the settings into their own slot.
        /// </summary>
        public void SaveSettings()
        {
            _preferences?.Save(SettingsSlot);
            _status = $"Saved the settings at {DateTime.Now:T}.";
        }

        private void RefreshSlots()
        {
            _slots = Game.GetSlots();
        }

        private string DescribeSlot(string slot)
        {
            SaveSlotInfo? info = _slots.FirstOrDefault(candidate => candidate.Name == slot);

            return info == null ? "empty" : info.SavedAt is { } savedAt ? $"saved {savedAt.ToLocalTime():g}" : "saved";
        }

        private void OnGUI()
        {
            CreateStyles();

            // Scale the panel with the screen, so it stays readable on a high resolution.
            float scale = Mathf.Max(1f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            GUILayout.BeginArea(new Rect(12f, 12f, PanelWidth, Screen.height / scale - 24f), GUI.skin.box);
            _scroll = GUILayout.BeginScrollView(_scroll);

            GUILayout.Label("Save Slots Demo", _title!);
            GUILayout.Label("Sagittaras Persistence", _note!);

            DrawSlots();
            DrawPlayer();
            DrawProgress();
            DrawSettings();

            GUILayout.FlexibleSpace();
            GUILayout.Label(_status, _note!);
            GUILayout.Label("A saved slot is kept up to date on pause, focus loss and quit. Tools > Sagittaras > Save Inspector shows the files.", _note!);

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawSlots()
        {
            GUILayout.Label("Game slot", _heading!);
            Color background = GUI.backgroundColor;
            foreach (string slot in GameSlots)
            {
                bool selected = slot == CurrentSlot;
                GUI.backgroundColor = selected ? new Color(0.45f, 0.75f, 1f) : background;
                if (GUILayout.Toggle(selected, $"{slot}   ·   {DescribeSlot(slot)}", GUI.skin.button) && !selected)
                {
                    SelectSlot(slot);
                }
            }

            GUI.backgroundColor = background;

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Save"))
            {
                SaveCurrentSlot();
            }

            if (GUILayout.Button("Load"))
            {
                SelectSlot(CurrentSlot);
            }

            if (GUILayout.Button("Delete"))
            {
                DeleteCurrentSlot();
            }

            GUILayout.EndHorizontal();
        }

        private void DrawPlayer()
        {
            GUILayout.Label("Player  ·  ISaveable<DemoPlayerState>", _heading!);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Left"))
            {
                Player.Move(Vector2.left);
            }

            if (GUILayout.Button("Right"))
            {
                Player.Move(Vector2.right);
            }

            if (GUILayout.Button("Up"))
            {
                Player.Move(Vector2.up);
            }

            if (GUILayout.Button("Down"))
            {
                Player.Move(Vector2.down);
            }

            if (GUILayout.Button("Color"))
            {
                Player.RandomizeColor();
            }

            GUILayout.EndHorizontal();

            Vector3 position = Player.transform.position;
            GUILayout.Label($"Position ({position.x:0}, {position.y:0})   Color #{ColorUtility.ToHtmlStringRGB(Player.Color)}");
        }

        private void DrawProgress()
        {
            GUILayout.Label("Progress  ·  [PersistentProperty]", _heading!);

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Coins {Progress.Coins}   Play time {Progress.PlayTime:0} s");
            if (GUILayout.Button("+1 coin", GUILayout.Width(80f)))
            {
                Progress.AddCoin();
            }

            GUILayout.EndHorizontal();

            string achievements = Progress.Achievements.Count == 0 ? "none yet" : string.Join(", ", Progress.Achievements);
            GUILayout.Label($"Achievements: {achievements}");
        }

        private void DrawSettings()
        {
            GUILayout.Label($"Settings  ·  own manager, slot '{SettingsSlot}'", _heading!);

            GUILayout.BeginHorizontal();
            GUILayout.Label("Name", GUILayout.Width(60f));
            Settings.PlayerName = GUILayout.TextField(Settings.PlayerName);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Music", GUILayout.Width(60f));
            Settings.MusicVolume = GUILayout.HorizontalSlider(Settings.MusicVolume, 0f, 1f);
            GUILayout.Label($"{Settings.MusicVolume:P0}", GUILayout.Width(44f));
            GUILayout.EndHorizontal();

            Settings.Difficulty = (DemoDifficulty)GUILayout.Toolbar((int)Settings.Difficulty, Difficulties);

            if (GUILayout.Button("Save settings"))
            {
                SaveSettings();
            }
        }

        private void CreateStyles()
        {
            _title ??= new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
            _heading ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, margin = new RectOffset(4, 4, 12, 2) };
            _note ??= new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 11 };
        }
    }
}
