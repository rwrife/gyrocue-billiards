using GyroCue.Core;
using GyroCue.Practice;
using NUnit.Framework;

namespace GyroCue.Tests.EditMode
{
    public sealed class LocalMatchStateTests
    {
        [Test]
        public void LegalPocketKeepsTurnAndMissPasses()
        {
            var match = new LocalMatchState();
            Resolve(match, new EightBallShotRecord(1, new[] { 1 }));

            Assert.That(match.CurrentPlayerIndex, Is.EqualTo(0));
            Assert.That(match.GetPlayerGroup(0), Is.EqualTo(EightBallGroup.Solids));
            Assert.That(match.GetPlayerGroup(1), Is.EqualTo(EightBallGroup.Stripes));
            Assert.That(match.GetPlayerScore(0), Is.EqualTo(1));
            Resolve(match, new EightBallShotRecord(2));
            Assert.That(match.CurrentPlayerIndex, Is.EqualTo(1));
            Assert.That(match.TurnNumber, Is.EqualTo(2));
        }

        [Test]
        public void FoulPassesAndRequiresPlacementBeforeNextShot()
        {
            var match = new LocalMatchState();
            var result = Resolve(match, new EightBallShotRecord(EightBallShotRecord.NoBall));

            Assert.That(result.FoulReason, Is.EqualTo(EightBallFoulReason.NoContact));
            Assert.That(match.CurrentPlayerIndex, Is.EqualTo(1));
            Assert.That(match.InputLocked, Is.True);
            Assert.That(match.TryBeginShot(), Is.False);
            Assert.That(match.TryCompleteCueBallPlacement(), Is.True);
            Assert.That(match.InputLocked, Is.False);
            Assert.That(match.TryBeginShot(), Is.True);
        }

        [Test]
        public void LegalEightBallWinLocksMatchAndResetRestoresRack()
        {
            var match = new LocalMatchState();
            Resolve(match, new EightBallShotRecord(1, new[] { 1, 2, 3, 4, 5, 6, 7 }));
            Resolve(match, new EightBallShotRecord(8, new[] { 8 }));

            Assert.That(match.Phase, Is.EqualTo(TurnLifecyclePhase.MatchWon));
            Assert.That(match.WinnerIndex, Is.EqualTo(0));
            Assert.That(match.TryBeginShot(), Is.False);
            Assert.That(match.TryResolveShot(new EightBallShotRecord(8), out _), Is.False);
            match.ResetMatch(playerOneStarts: false);
            Assert.That(match.Phase, Is.EqualTo(TurnLifecyclePhase.AwaitingShot));
            Assert.That(match.CurrentPlayerIndex, Is.EqualTo(1));
            Assert.That(match.WinnerIndex, Is.Null);
            Assert.That(match.RemainingSolids, Is.EqualTo(7));
            Assert.That(match.IsBallOnTable(8), Is.True);
            Assert.That(match.GetPlayerGroup(0), Is.EqualTo(EightBallGroup.Unassigned));
        }

        [Test]
        public void EarlyEightBallAwardsWinToOpponent()
        {
            var match = new LocalMatchState();
            match.ResetMatch(playerOneStarts: false);
            Resolve(match, new EightBallShotRecord(1, new[] { 8 }));

            Assert.That(match.Phase, Is.EqualTo(TurnLifecyclePhase.MatchLost));
            Assert.That(match.WinnerIndex, Is.EqualTo(0));
            Assert.That(match.InputLocked, Is.True);
        }

        [Test]
        public void InvalidShotTransitionsDoNotMutateRules()
        {
            var match = new LocalMatchState();
            Assert.That(match.TryResolveShot(new EightBallShotRecord(1, new[] { 1 }), out _), Is.False);
            Assert.That(match.IsBallOnTable(1), Is.True);
            Assert.That(match.TryBeginShot(), Is.True);
            Assert.That(match.TryBeginShot(), Is.False);
            Assert.That(match.TryResolveShot(new EightBallShotRecord(1, new[] { 1 }), out _), Is.True);
            Assert.That(match.TryResolveShot(new EightBallShotRecord(2, new[] { 2 }), out _), Is.False);
            Assert.That(match.IsBallOnTable(2), Is.True);
        }

        private static EightBallShotResolution Resolve(LocalMatchState match, EightBallShotRecord shot)
        {
            Assert.That(match.TryBeginShot(), Is.True);
            Assert.That(match.TryResolveShot(shot, out var resolution), Is.True);
            return resolution;
        }
    }
}
