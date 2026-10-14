using System;

// 스킵과 공개 순서를 UI/코루틴과 분리해서 관리합니다.
public class GachaRevealSequence
{
    private readonly GachaPokemon[] results;
    public int CurrentIndex { get; private set; }
    public bool SkipRequested { get; private set; }
    public bool Finished { get; private set; }
    public bool CurrentHasCutscene => !Finished && IsCutsceneGrade(results[CurrentIndex].grade);
    public bool HasNext => !Finished &&
        (SkipRequested ? FindNextCutscene(CurrentIndex + 1) : CurrentIndex + 1) < results.Length;

    public GachaRevealSequence(GachaPokemon[] results)
    {
        if (results == null || results.Length == 0)
            throw new ArgumentException("공개할 뽑기 결과가 없습니다.");
        foreach (GachaPokemon result in results)
            if (result == null) throw new ArgumentException("빈 뽑기 결과가 있습니다.");
        this.results = results;
    }

    public void RequestSkip()
    {
        if (Finished) return;
        SkipRequested = true;
        // 지금 유니크/레전드리라면 컷신을 중단하거나 다음 결과로 이동하지 않습니다.
        if (!CurrentHasCutscene) GoTo(FindNextCutscene(CurrentIndex + 1));
    }

    public void Advance()
    {
        if (Finished) return;
        GoTo(SkipRequested ? FindNextCutscene(CurrentIndex + 1) : CurrentIndex + 1);
    }

    private int FindNextCutscene(int start)
    {
        for (int i = start; i < results.Length; i++)
            if (IsCutsceneGrade(results[i].grade)) return i;
        return results.Length;
    }

    public static bool IsCutsceneGrade(GachaGrade grade)
    {
        return (int)grade >= (int)GachaGrade.Unique && (int)grade < GachaService.GradeCount;
    }

    private void GoTo(int index)
    {
        if (index >= results.Length) Finished = true;
        else CurrentIndex = index;
    }
}
