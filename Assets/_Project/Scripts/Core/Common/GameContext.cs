// Core 서비스 묶음. 부트스트랩이 씬마다 한 번 만들고 IGameContextBinder로 월드와 UI에 나눠 준다.
// 플레이어 데이터는 GameSession의 PlayerProgress를 그대로 받아 씬을 옮겨도 유지된다.
namespace VoxelMagic.Core
{
    public sealed class GameContext
    {
        private GameContext() { }

        public GameBalanceConfig Balance { get; private set; }
        public FarmConfig FarmConfig { get; private set; }
        public FishingConfig FishingConfig { get; private set; }
        public PlayerConfig PlayerConfig { get; private set; }

        public IRandom Random { get; private set; }
        public Inventory Inventory { get; private set; }
        public FarmGrid FarmGrid { get; private set; }
        public FarmService Farm { get; private set; }
        public ScoreBook Score { get; private set; }
        public MaterialJournal Journal { get; private set; }
        public RequestLog Requests { get; private set; }
        /// <summary>크리처 전달 대화 한 번의 단계 (크리처·고르기 창이 따라감).</summary>
        public DeliverySession Delivery { get; private set; }
        /// <summary>예/아니요 확인 창 요청 창구.</summary>
        public ConfirmChannel Confirm { get; private set; }
        public FishingSession Fishing { get; private set; }
        /// <summary>낚시 UI가 따라갈 캐릭터·찌 위치 (씬마다).</summary>
        public FishingAnchor FishingAnchor { get; private set; }
        public PromptChannel Prompt { get; private set; }
        public TimePause Pause { get; private set; }
        public ScreenStack Screens { get; private set; }
        public HudState Hud { get; private set; }
        /// <summary>책(메뉴) 화면의 탭·먼저 보여 줄 의뢰.</summary>
        public BookState Book { get; private set; }
        /// <summary>초상화가 있는 대사(크리처 대화·수업) 재생 창구.</summary>
        public DialogueChannel Dialogue { get; private set; }
        /// <summary>마력·기력(UI 상태 바가 읽음). 규칙 쪽 모델이 생기면 SetVitals로 연결한다. 없으면 null.</summary>
        public IPlayerVitals Vitals { get; private set; }
        /// <summary>날짜·시각(UI 시간대 HUD가 읽음). 진행 상태에 게임 시계가 있으면 그것, 없으면 null.</summary>
        public IGameTime Time { get; private set; }
        /// <summary>게임 시계 (씬을 넘어 유지, PlayerProgress 소속). 없으면 null.</summary>
        public GameClock Clock => Progress?.Clock;
        /// <summary>하루 시작·끝 진행자 (PlayerProgress 소속). 없으면 null.</summary>
        public DayFlow Days => Progress?.Days;
        /// <summary>오늘의 채집 자리 (PlayerProgress 소속). 없으면 null.</summary>
        public GatherDayState GatherDay => Progress?.Gathering;
        /// <summary>오늘의 게시판 (PlayerProgress 소속). 없으면 null.</summary>
        public RequestBoardState Board => Progress?.Board;
        public GameMessages Messages { get; private set; }

        public PlayerProgress Progress { get; private set; }

        /// <summary>배운 주문·걸린 효과 (PlayerProgress 소속, 씬을 넘어 유지).</summary>
        public SpellBook Spells => Progress?.Spells;
        /// <summary>지금 시전을 시작해도 되는지 판단 (씬마다).</summary>
        public SpellCastGate SpellGate { get; private set; }
        /// <summary>과외 한 번의 상태 (DESIGN_TUTORING).</summary>
        public TutoringSession Tutoring { get; private set; }
        /// <summary>시전 HUD가 읽는 상태 창구 (씬마다).</summary>
        public SpellCastChannel SpellChannel { get; private set; }
        /// <summary>마법진 그리기 화면 창구 (씬마다).</summary>
        public SpellDrawingPad SpellDrawing { get; private set; }
        /// <summary>장면이 거는 마법진 규칙 (보스전 시간 정지·축제 불꽃 잠금 등, 씬마다).</summary>
        public SpellDrawingRules DrawingRules { get; private set; }
        /// <summary>마법진 그리기를 여는 입구 (과외·장면). 플레이어의 DrawingSpellInput이 SetSpellDrawingCommands로 연결한다. 없으면 null.</summary>
        public ISpellDrawingCommands SpellDrawingCommands { get; private set; }
        public void SetSpellDrawingCommands(ISpellDrawingCommands commands) => SpellDrawingCommands = commands;
        /// <summary>음성 설정 (켬/끔·마이크). 음성 서비스가 SetVoiceSettings로 연결한다. 없으면 null.</summary>
        public IVoiceSettingsPort VoiceSettings { get; private set; }

        /// <summary>플레이어 데이터(인벤토리·점수·도감·의뢰)는 씬을 넘어 유지되는 progress의 것을 쓰고, 나머지는 씬마다 새로 만든다.</summary>
        public void SetVitals(IPlayerVitals vitals) => Vitals = vitals;
        public void SetTime(IGameTime time) => Time = time;
        public void SetVoiceSettings(IVoiceSettingsPort port) => VoiceSettings = port;
        /// <summary>스킬 시전 (스킬 HUD 칸 클릭). 플레이어의 SpellCaster가 SetSpellSkills로 연결한다. 없으면 null.</summary>
        public ISpellSkillCommands SpellSkills { get; private set; }
        public void SetSpellSkills(ISpellSkillCommands commands) => SpellSkills = commands;

        public static GameContext Create(GameBalanceConfig balance, FarmConfig farm, FishingConfig fishing,
            PlayerConfig player, PlayerProgress progress, IRandom random)
        {
            if (progress == null) throw new System.ArgumentNullException(nameof(progress));
            var context = new GameContext
            {
                Balance = balance,
                FarmConfig = farm,
                FishingConfig = fishing,
                PlayerConfig = player,
                Random = random,
                Progress = progress,
                Time = progress.Clock,
                Messages = new GameMessages(),
                Prompt = new PromptChannel(),
                FishingAnchor = new FishingAnchor(),
                Journal = progress.Journal,
                Inventory = progress.Inventory,
                Score = progress.Score,
                Requests = progress.Requests,
                // 밭 격자는 진행 상태 소속(씬을 넘어 하나). 진행 상태에 세계가 아직 없으면(시험용) 이 씬에서만 쓰는 격자.
                FarmGrid = progress.Farm ?? new FarmGrid(farm.GridSize, new TimedGrowthRule())
            };
            context.Pause = new TimePause();
            context.Screens = new ScreenStack(context.Pause);
            context.Hud = new HudState();
            context.Book = new BookState();
            context.Dialogue = new DialogueChannel();
            context.Delivery = new DeliverySession(context.Requests);
            context.Confirm = new ConfirmChannel();
            context.Farm = new FarmService(context.FarmGrid, context.Inventory, random, context.Messages);
            context.Fishing = new FishingSession(fishing, context.Inventory, random, context.Messages,
                balance.AcquiredInfoSeconds);
            context.Fishing.SpeedModifier = new SlowSpellFishModifier(progress.Spells);
            context.SpellGate = new SpellCastGate(context.Pause, context.Screens, context.Dialogue,
                () => progress.Clock, () => context.Fishing.IsBusy);
            context.SpellChannel = new SpellCastChannel();
            context.SpellDrawing = new SpellDrawingPad();
            context.DrawingRules = new SpellDrawingRules();
            context.Tutoring = new TutoringSession(progress.Tutoring, progress.Spells.Learned, progress.Score);
            return context;
        }
    }
}
