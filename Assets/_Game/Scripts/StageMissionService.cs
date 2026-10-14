using System;
using System.Collections.Generic;

// 화면과 분리한 일회성 스테이지 미션입니다. 수령 기록과 보상은 함께 저장합니다.
public sealed class StageMissionService
{
    public const int Interval = 10;
    public const int BallsPerMission = 10;
    private readonly GachaService save;
    public StageMissionService(GachaService save) { this.save = save ?? throw new ArgumentNullException(nameof(save)); }
    public int HighestStage => save.State.highestStage;
    public int Balls => save.State.currency;
    public int ClaimableCount => CountClaimable(save.State);
    public static bool IsMilestone(int stage) => stage >= Interval && stage <= StageDesign.MaxStage && stage % Interval == 0;
    public bool IsClaimed(int stage) => save.State.claimedStageMissions != null && save.State.claimedStageMissions.Contains(stage);
    public bool CanClaim(int stage) => IsMilestone(stage) && stage <= HighestStage && !IsClaimed(stage);
    public static int CountClaimable(GachaSaveData state)
    {
        int count = 0;
        for (int stage = Interval; stage <= Math.Min(state.highestStage, StageDesign.MaxStage); stage += Interval)
            if (state.claimedStageMissions == null || !state.claimedStageMissions.Contains(stage)) count++;
        return count;
    }
    public int Claim(int stage)
    {
        if (!IsMilestone(stage)) throw new ArgumentOutOfRangeException(nameof(stage));
        save.UpdateGrowth(next => {
            if (stage > next.highestStage) throw new InvalidOperationException("해당 스테이지를 먼저 클리어하세요.");
            if (next.claimedStageMissions == null) next.claimedStageMissions = new List<int>();
            if (next.claimedStageMissions.Contains(stage)) throw new InvalidOperationException("이미 수령한 미션입니다.");
            next.currency = checked(next.currency + BallsPerMission);
            next.claimedStageMissions.Add(stage);
        });
        return BallsPerMission;
    }
    public int ClaimAll()
    {
        int count = ClaimableCount;
        if (count == 0) return 0;
        int reward = checked(count * BallsPerMission);
        save.UpdateGrowth(next => {
            if (next.claimedStageMissions == null) next.claimedStageMissions = new List<int>();
            for (int stage = Interval; stage <= Math.Min(next.highestStage, StageDesign.MaxStage); stage += Interval)
                if (!next.claimedStageMissions.Contains(stage)) next.claimedStageMissions.Add(stage);
            next.currency = checked(next.currency + reward);
        });
        return reward;
    }
}
