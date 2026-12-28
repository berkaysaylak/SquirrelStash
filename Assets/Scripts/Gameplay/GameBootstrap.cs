using System;
using System.Collections;
using System.Collections.Generic;
using SquirrelStash.Core.Data;
using SquirrelStash.Core.Events;
using SquirrelStash.Core.Services;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

namespace SquirrelStash.Gameplay
{
    public enum GameState { Loading, Menu, Playing, OutOfMoves, Won }

    public sealed class GameBootstrap : MonoBehaviour
    {
        // Sahne yeniden yuklenince acilacak level; 0 ise menu.
        private static int _requested;

        private readonly IAdService _ads = new StubAdService();
        private readonly string[] _languages = { "tr", "en" };
        private readonly string[] _tables = new string[2];
        private readonly List<LevelData> _levels = new List<LevelData>();
        private EventAggregator _events;
        private Camera _camera;
        private bool _finished;
        private EffectsController _effects;
        private float _calm, _ending;
        private int _pieces, _bombs;

        public GameState State { get; private set; } = GameState.Loading;
        public IReadOnlyList<LevelData> Levels => _levels;
        public EconomyService Economy { get; private set; }
        public LocalizationService Loc { get; private set; }
        public SettingsController Settings { get; private set; }

        public LevelData Level { get; private set; }
        public BoardSpawner Board { get; private set; }
        public TurnController Turns { get; private set; }
        public BoardEvolutionController Evolution { get; private set; }
        public GoalTracker Goals { get; private set; }
        public MoveCounterController Moves { get; private set; }
        public ScoreController Score { get; private set; }

        public TutorialController Tutorial { get; private set; }
        public AudioController Audio { get; private set; }
        public BlockerController Blockers { get; private set; }
        public CrowController Crow { get; private set; }
        public EffectsController Effects => _effects;
        public float FlashTime { get; private set; } = -10f;
        public void Flash() => FlashTime = Time.time;
        // Sonuc penceresi, sahnedeki hareket bitince acilir.
        public bool ResultReady { get; private set; }
        public int EarnedStars { get; private set; }
        public int EarnedCoins { get; private set; }
        public bool Paused { get; set; }
        public bool StoryOpen { get; set; }
        // Ust ve alt arayuzun piksel yuksekligi; tahta girdisi bu seritlerde yok sayilir.
        public float TopPixels { get; set; }
        public float BottomPixels { get; set; }
        public string EvolvedId { get; private set; }
        public int EvolvedStage { get; private set; }
        public float EvolutionTime { get; private set; } = -10f;

        private IEnumerator Start()
        {
            // Android varsayilani 30 FPS.
            Application.targetFrameRate = 60;
            for (var i = 0; i < _languages.Length; i++)
            {
                var index = i;
                yield return Read($"Localization/{_languages[i]}.json", text => _tables[index] = text);
            }

            // Sirali dosyalar bitene kadar okunur; yeni level icin kod gerekmez.
            for (var number = 1; ; number++)
            {
                var before = _levels.Count;
                yield return Read($"Levels/level_{number:000}.json", text => _levels.Add(JsonUtility.FromJson<LevelData>(text)), true);
                if (_levels.Count == before) break;
            }

            var save = new AtomicJsonSaveService(Application.persistentDataPath);
            _events = new EventAggregator();
            Audio = gameObject.AddComponent<AudioController>();
            Audio.Bind(_events);
            Settings = new SettingsController(_events, save, Audio);
            Economy = new EconomyService(save);
            Loc = new LocalizationService(_events, Settings.Settings.language);
            for (var i = 0; i < _languages.Length; i++) Loc.AddTable(_languages[i], _tables[i]);

            _camera = Camera.main;
            _camera.orthographic = true;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.55f, 0.77f, 0.4f);
            _camera.allowMSAA = true;

            if (_requested > 0 && _requested <= _levels.Count) Build(_levels[_requested - 1]);
            else State = GameState.Menu;
        }

        private static IEnumerator Read(string relative, Action<string> loaded, bool optional = false)
        {
            var path = $"{Application.streamingAssetsPath}/{relative}";
            if (!path.Contains("://")) path = new Uri(path).AbsoluteUri;
            using (var request = UnityWebRequest.Get(path))
            {
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success) loaded(request.downloadHandler.text);
                else if (!optional) Debug.LogError($"Dosya yuklenemedi: {path} - {request.error}");
            }
        }

        private void Build(LevelData level)
        {
            Level = level;
            Board = new BoardSpawner(new PoolService(transform));
            FitCamera();
            Board.Spawn(level);
            Scenery.Build(transform, BoardSpawner.Columns, BoardSpawner.Rows);

            var blockers = Blockers = new BlockerController(_events, Board);
            var drops = new StoryDropController(_events, Board);
            Evolution = new BoardEvolutionController(_events, Board, blockers, level.evolutionRules, transform);
            Score = new ScoreController(_events);
            Goals = new GoalTracker(_events, level.goals);
            Moves = new MoveCounterController(_events, level.moveLimit);
            var boss = level.goals.Find(g => g.type == "Boss");
            if (boss != null) Crow = new CrowController(_events, Board, boss.count);

            _effects = gameObject.AddComponent<EffectsController>();
            _effects.Init(_events, _camera, Evolution.State,
                BoardSpawner.Columns * BoardSpawner.Spacing * 0.5f + 0.2f);
            Turns = gameObject.AddComponent<TurnController>();
            Turns.Init(this, _events, drops, _camera);

            _events.Subscribe<LevelWonEvent>(_ => State = GameState.Won);
            _events.Subscribe<OutOfMovesEvent>(_ => State = GameState.OutOfMoves);
            // MoveCounter'dan sonra: kazanma hamlesi de dusulmus olur.
            _events.Subscribe<TurnEndedEvent>(_ => Finish());
            _events.Subscribe<MatchResolvedEvent>(e => _pieces += e.Count);
            _events.Subscribe<ItemsClearedEvent>(e => _pieces += e.Count);
            _events.Subscribe<PineconeActivatedEvent>(_ => _bombs++);
            _events.Subscribe<TurnEndedEvent>(_ => FlushQuests(0));
            _events.Subscribe<ItemEvolvedEvent>(e =>
            {
                EvolvedId = e.ItemId;
                EvolvedStage = e.Stage;
                EvolutionTime = Time.time;
            });
            StoryOpen = !string.IsNullOrEmpty(level.storyKey);
            if (!string.IsNullOrEmpty(level.tutorial))
            {
                Tutorial = gameObject.AddComponent<TutorialController>();
                Tutorial.Init(this, _events, level.tutorial);
            }
            State = GameState.Playing;
        }

        private void Finish()
        {
            if (State != GameState.Won || _finished) return;
            _finished = true;
            if (Tutorial != null)
            {
                Economy.CompleteTutorial(Level.levelId);
                return;
            }
            var left = Mathf.Max(0, Moves.Remaining);
            EarnedStars = ScoreController.Stars(left, Level.moveLimit);
            Score.AddMoveBonus(left);
            Score.Frozen = true;
            FlushQuests(1);
            EarnedCoins = Economy.CompleteLevel(Level.levelId, EarnedStars, Score.Points, Level.treeReward.amount);
        }

        private void FlushQuests(int wins)
        {
            if (Tutorial == null) Economy.AddQuestProgress(_pieces, _bombs, wins);
            _pieces = _bombs = 0;
        }

        public bool Animating
        {
            get
            {
                if (Turns.IsBusy || _effects.Busy || RainEffect.Active > 0 || Time.time - EvolutionTime < 1.7f) return true;
                foreach (var item in Board.Items)
                    if (item.GetComponent<ItemAnimator>().IsAnimating) return true;
                return false;
            }
        }

        private void Update()
        {
            if (State != GameState.Won && State != GameState.OutOfMoves)
            {
                ResultReady = false;
                _calm = _ending = 0f;
                return;
            }
            _ending += Time.deltaTime;
            _calm = Animating ? 0f : _calm + Time.deltaTime;
            // Ust sinir: beklenmedik bir takilmada pencere yine acilir.
            ResultReady = _calm > 0.6f || _ending > 10f;
        }

        public Vector2 ToVirtual(Vector2Int cell)
        {
            var point = _camera.WorldToScreenPoint(BoardSpawner.World(cell));
            return new Vector2((point.x - Ui.Offset) / Ui.S, (Screen.height - point.y - Ui.Top) / Ui.S);
        }

        // Hafif acili kamera; ust hedef paneli ve alt boost cubugu icin pay birakilir.
        private void FitCamera()
        {
            var halfWidth = BoardSpawner.Columns * BoardSpawner.Spacing * 0.5f + 0.25f;
            var halfDepth = BoardSpawner.Rows * BoardSpawner.Spacing * 0.5f + 0.25f;
            var size = Mathf.Max(halfDepth / 0.7f, halfWidth / _camera.aspect);
            var rotation = Quaternion.Euler(80f, 0f, 0f);
            var focus = new Vector3(0f, 0.5f, -size * 0.1f);
            _camera.orthographicSize = size;
            _camera.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * 14f, rotation);
        }

        public void GrantExtraMoves()
        {
            if (State != GameState.OutOfMoves) return;
            _ads.ShowRewarded(watched =>
            {
                if (!watched) return;
                _events.Publish(new ExtraMovesGrantedEvent(Level.extraMovesConfig.amount));
                State = GameState.Playing;
            });
        }

        public void OpenLevel(int levelId)
        {
            _requested = levelId;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void OpenMenu() => OpenLevel(0);

        public void ResetProgress()
        {
            Settings.ResetProgress();
            OpenMenu();
        }
    }
}
