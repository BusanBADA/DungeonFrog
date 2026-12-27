using UnityEngine;

/// <summary>미션 창의 문구. Assets/Resources/UI/MissionTexts 에서 고친다.</summary>
public class MissionTexts : ScriptableObject
{
    [Tooltip("{0} 스테이지 번호")]
    public string title;
    [Tooltip("현자의 요구. {0} 메인의 필요 수량, {1} 서브의 필요 수량")]
    [TextArea] public string request;

    [Header("할 일 (위에서부터 표시되는 순서)")]
    public string talk;
    [Tooltip("{0} 모은 수, {1} 필요 수량")]
    public string mainIngredient;
    [Tooltip("{0} 모은 수, {1} 필요 수량")]
    public string subIngredient;
    [Tooltip("{0} 모은 수, {1} 필요 수량. 향신료가 없어도 통과하는 스테이지에서 쓴다.")]
    public string spice;
    [Tooltip("{0} 모은 수, {1} 필요 수량, {2} 통과에 필요한 가장 낮은 향신료")]
    public string requiredSpice;
    public string fillCauldron;
    public string cook;
    public string serve;

    [Header("요리를 바친 뒤")]
    [TextArea] public string served;
}
