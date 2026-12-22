using System.Collections.Generic;
using GyroCue.Practice;
using NUnit.Framework;

namespace GyroCue.Tests.EditMode
{
    public sealed class BallTrackerModelTests
    {
        [Test]
        public void Snapshot_GroupsBallsStillOnTheTable()
        {
            var gone = new HashSet<int> { 2, 8, 11, 15 };

            var snapshot = BallTrackerSnapshot.Build(number => !gone.Contains(number));

            Assert.That(snapshot.SolidsOnTable, Is.EqualTo(new[] { 1, 3, 4, 5, 6, 7 }));
            Assert.That(snapshot.StripesOnTable, Is.EqualTo(new[] { 9, 10, 12, 13, 14 }));
            Assert.That(snapshot.EightBallOnTable, Is.False);
            Assert.That(snapshot.TotalObjectBallsOnTable, Is.EqualTo(11));
        }

        [Test]
        public void Snapshot_NeverAsksAboutTheCueBall()
        {
            var asked = new List<int>();

            BallTrackerSnapshot.Build(number =>
            {
                asked.Add(number);
                return true;
            });

            Assert.That(asked, Does.Not.Contain(EightBallBall.CueBallNumber));
            Assert.That(asked, Has.Count.EqualTo(15));
        }

        [Test]
        public void Snapshot_FromRules_TracksPocketedBalls()
        {
            var rules = new EightBallRules();
            rules.ResolveShot(0, new EightBallShotRecord(3, new[] { 3, 12 }, false, null));

            var snapshot = BallTrackerSnapshot.FromRules(rules);

            Assert.That(snapshot.RemainingSolids, Is.EqualTo(rules.RemainingSolids));
            Assert.That(snapshot.RemainingStripes, Is.EqualTo(rules.RemainingStripes));
            Assert.That(snapshot.SolidsOnTable, Does.Not.Contain(3));
            Assert.That(snapshot.StripesOnTable, Does.Not.Contain(12));
        }

        [Test]
        public void RemainingFor_FollowsTheGroupAndFlagsOnTheEight()
        {
            var solidsCleared = BallTrackerSnapshot.Build(number => number > 7);

            Assert.That(solidsCleared.RemainingFor(EightBallGroup.Unassigned), Is.Empty);
            Assert.That(solidsCleared.RemainingFor(EightBallGroup.Stripes), Has.Count.EqualTo(7));
            Assert.That(solidsCleared.IsOnTheEight(EightBallGroup.Solids), Is.True);
            Assert.That(solidsCleared.IsOnTheEight(EightBallGroup.Stripes), Is.False);
            Assert.That(solidsCleared.IsOnTheEight(EightBallGroup.Unassigned), Is.False);

            var eightGone = BallTrackerSnapshot.Build(number => number > 8);
            Assert.That(eightGone.IsOnTheEight(EightBallGroup.Solids), Is.False);
        }

        [Test]
        public void HistoryEntry_SummarizesDistinctObjectBallsAndFouls()
        {
            var entry = new ShotHistoryEntry(3, new[] { 11, 2, 0, 11 }, cueBallScratched: true, miscued: false);

            Assert.That(entry.PocketedBallNumbers, Is.EqualTo(new[] { 2, 11 }));
            Assert.That(entry.Summary, Is.EqualTo("3: sank 2, 11 · scratch"));
            Assert.That(new ShotHistoryEntry(4, null, false, true).Summary, Is.EqualTo("4: no balls · miscue"));
            Assert.That(default(ShotHistoryEntry).Summary, Is.EqualTo("0: no balls"));
        }

        [Test]
        public void HistoryLog_KeepsNewestFirstWithinCapacity()
        {
            var log = new ShotHistoryLog(capacity: 3);
            var changes = 0;
            log.Changed += () => changes++;

            for (var shot = 1; shot <= 5; shot++)
            {
                log.Add(new ShotHistoryEntry(shot, null, false, false));
            }

            Assert.That(log.Entries, Has.Count.EqualTo(3));
            Assert.That(log.Entries[0].ShotNumber, Is.EqualTo(5));
            Assert.That(log.Entries[2].ShotNumber, Is.EqualTo(3));
            Assert.That(changes, Is.EqualTo(5));

            log.Clear();
            log.Clear();
            Assert.That(log.Entries, Is.Empty);
            Assert.That(changes, Is.EqualTo(6), "clearing an empty log is not a change");
        }
    }
}
