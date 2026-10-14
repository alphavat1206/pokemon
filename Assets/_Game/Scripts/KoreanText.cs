// 한글 이름의 받침 유무에 따라 조사를 붙이는 공통 함수입니다.
public static class KoreanText
{
    public static string WithParticle(string text, string withFinal, string withoutFinal)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        text = text.TrimEnd();
        char last = text[text.Length - 1];

        // 한글 완성형 음절은 28개 종성 조합 단위로 배치되어 있습니다.
        bool hasFinal = last >= '\uAC00' && last <= '\uD7A3' &&
            (last - '\uAC00') % 28 != 0;

        return text + (hasFinal ? withFinal : withoutFinal);
    }
}
