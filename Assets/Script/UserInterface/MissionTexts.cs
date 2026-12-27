using UnityEngine;

/// <summary>미션 창의 문구. Assets/Resources/UI/MissionTexts 에서 고친다.</summary>
public class MissionTexts : ScriptableObject
{
    [Tooltip("{0} 스테이지 번호")]
    public string title;
    [Tooltip("현자의 요구. {0} 메인과 서브의 필요 수량. 요구를 무작위로 뽑는 기능이 생기면 그 내용으로 바꾼다.")]
    [TextArea] public string request;

    [Header("할 일 (위에서부터 표시되는 순서)")]
    public string talk;
    [Tooltip("{0} 모은 수, {1} 필요 수량")]
    public string mainIngredient;
    [Tooltip("{0} 모은 수, {1} 필요 수량")]
    public string subIngredient;
    [Tooltip("{0} 모은 수, {1} 필요 수량. 향신료는 아직 게임에 없어 항상 0이다.")]
    public string spice;
    public string fillCauldron;
    public string cook;
    public string serve;

    [Header("요리를 바친 뒤")]
    [TextArea] public string served;
}
