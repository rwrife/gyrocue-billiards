using GyroCue.Core;

namespace GyroCue.Practice
{
    public sealed class LocalMatchState
    {
        private readonly EightBallRules rules = new EightBallRules();
        private readonly TurnStateMachine turns = new TurnStateMachine();

        public int CurrentPlayerIndex => turns.CurrentPlayerIndex;
        public int TurnNumber => turns.TurnNumber;
        public TurnLifecyclePhase Phase => turns.Phase;
        public bool RequiresCueBallPlacement => turns.RequiresCueBallPlacement;
        public bool InputLocked => turns.InputLocked;
        public int? WinnerIndex { get; private set; }
        public int RemainingSolids => rules.RemainingSolids;
        public int RemainingStripes => rules.RemainingStripes;

        public EightBallGroup GetPlayerGroup(int playerIndex) => rules.GetPlayerGroup(playerIndex);
        public int GetPlayerScore(int playerIndex) => rules.GetPlayerScore(playerIndex);
        public bool IsBallOnTable(int ballNumber) => rules.IsBallOnTable(ballNumber);

        public void ResetMatch(bool playerOneStarts = true)
        {
            rules.ResetMatch();
            turns.ResetMatch(playerOneStarts);
            WinnerIndex = null;
        }

        public bool TryBeginShot() => turns.TryBeginShot();

        public bool TryCompleteCueBallPlacement() => turns.TryCompleteCueBallPlacement();

        public bool TryResolveShot(EightBallShotRecord shot, out EightBallShotResolution resolution)
        {
            resolution = default;
            if (!turns.TryMarkSimulationComplete())
            {
                return false;
            }

            var shooter = turns.CurrentPlayerIndex;
            resolution = rules.ResolveShot(shooter, shot);
            turns.TryResolveTurn(resolution.TurnResolution);
            if (resolution.TurnResolution.WonMatch)
            {
                WinnerIndex = shooter;
            }
            else if (resolution.TurnResolution.LostMatch)
            {
                WinnerIndex = 1 - shooter;
            }

            return true;
        }
    }
}
