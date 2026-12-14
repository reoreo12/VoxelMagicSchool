// 뒷산 전용 서비스 묶음 (시간대·채집·포획·알림). GameContext는 그대로 두고 뒷산 부트스트랩이 따로 만들어 나눠 준다.
namespace VoxelMagic.Core
{
    public interface IMountainContextBinder
    {
        void Bind(MountainContext context);
    }

    public sealed class MountainContext
    {
        public MountainContext(GameContext game, TimeOfDayState time, GatheringService gathering, CaptureService capture,
            MountainMessages messages)
        {
            Game = game;
            Time = time;
            Gathering = gathering;
            Capture = capture;
            Messages = messages;
        }

        public GameContext Game { get; }
        public TimeOfDayState Time { get; }
        public GatheringService Gathering { get; }
        public CaptureService Capture { get; }
        public MountainMessages Messages { get; }
    }
}
