using UnityEngine;
using UnityEngine.Audio;

/// <summary>게임 안에서 나는 소리. 언제 쓰는지는 공통 기획서 8장을 따른다.</summary>
public enum GameSound
{
    None,
    Footstep,
    Jump,
    Land,
    Attack,
    Hit,
    DeathWolf,
    DeathMerman,
    DeathTreant,
    Pickup,
    ItemDrop,
    StoragePut,
    StorageTake,
    CookAdd,
    Cook,
    CookDone,
    Serve,
    Gate,
    SageSpeak,
    HurtScratch,
    HurtHarpoon,
    HurtFist,
    GroanA, // GroanA~D는 PlayerHealth가 차례로 세므로 붙어 있어야 한다.
    GroanB,
    GroanC,
    GroanD,
    SageEat,
    FailJingle,
    SageTaste,
    SageDelight, // SageDelight~SageMixed는 목소리이므로 붙어 있어야 한다.
    SageApprove,
    SageNeutral,
    SageDisgust,
    SageAngry,
    SageMixed,
    StageClear,
    RewardAppear,
    RewardPick,
    SageMunch,
    ChestOpen,
    SagePraise,
    SageSnore,
    StageStairs,
    SageTongue,
    SageGag,
    SageSpit,
    Paper,
    EndingTitle,
    EndingClear,
    EndingPerfect,
    IntroBoom,
    IntroTitle,
    StaffAttack,
}

/// <summary>
/// 게임 소리 목록. Assets/Resources/Audio/GameSoundSettings 에서 소리 파일을 바꾸면 게임 전체에 적용된다.
/// 볼륨은 여기가 아니라 메뉴 Tools > Audio > 볼륨 조절 에서 정한다.
/// </summary>
public class GameSoundSettings : ScriptableObject
{
    public const string ResourcePath = "Audio/GameSoundSettings";

    [Header("플레이어")]
    [SerializeField] private AudioClip footstep;
    [SerializeField] private AudioClip jump;
    [SerializeField] private AudioClip land;
    [SerializeField] private AudioClip attack;
    [Tooltip("뼈 소지팡이로 마법 구슬을 쏠 때")]
    [SerializeField] private AudioClip staffAttack;
    [SerializeField] private AudioClip pickup;
    [SerializeField] private AudioClip itemDrop;
    [Tooltip("채집하는 동안 반복")]
    [SerializeField] private AudioClip gatherLoop;
    [Tooltip("재료를 먹는 동안 반복")]
    [SerializeField] private AudioClip eatLoop;

    [Header("플레이어 피격")]
    [Tooltip("늑대")]
    [SerializeField] private AudioClip hurtScratch;
    [Tooltip("어인")]
    [SerializeField] private AudioClip hurtHarpoon;
    [Tooltip("걷는 나무")]
    [SerializeField] private AudioClip hurtFist;
    [SerializeField] private AudioClip groanA;
    [SerializeField] private AudioClip groanB;
    [SerializeField] private AudioClip groanC;
    [SerializeField] private AudioClip groanD;

    [Header("실패")]
    [SerializeField] private AudioClip sageEat;
    [SerializeField] private AudioClip failJingle;

    [Header("심사, 보상")]
    [SerializeField] private AudioClip sageTaste;
    [Tooltip("바친 요리를 쩝쩝 먹는 소리. 길이를 바꾸면 InGameMenuUI 프리팹의 SageEatView도 맞춘다.")]
    [SerializeField] private AudioClip sageMunch;
    [Tooltip("90점 이상으로 통과")]
    [SerializeField] private AudioClip sageDelight;
    [Tooltip("통과")]
    [SerializeField] private AudioClip sageApprove;
    [Tooltip("60점 이상이지만 실패")]
    [SerializeField] private AudioClip sageNeutral;
    [Tooltip("40점 이상으로 실패")]
    [SerializeField] private AudioClip sageDisgust;
    [Tooltip("40점 미만으로 실패")]
    [SerializeField] private AudioClip sageAngry;
    [Tooltip("잡탕")]
    [SerializeField] private AudioClip sageMixed;
    [Tooltip("완벽한 요리를 칭찬하는 한마디가 나올 때의 트럼펫")]
    [SerializeField] private AudioClip sagePraise;
    [Tooltip("침묵이 끝나고 한마디가 나올 때까지 반복하는 드럼롤 음악")]
    [SerializeField] private AudioClip judgeRollMusic;
    [SerializeField] private AudioClip stageClear;
    [SerializeField] private AudioClip rewardAppear;
    [SerializeField] private AudioClip rewardPick;

    [Header("몬스터")]
    [SerializeField] private AudioClip hit;
    [SerializeField] private AudioClip deathWolf;
    [SerializeField] private AudioClip deathMerman;
    [SerializeField] private AudioClip deathTreant;

    [Header("다음 스테이지로 가는 애니메이션")]
    [Tooltip("현자가 드러누워 자는 소리")]
    [SerializeField] private AudioClip sageSnore;
    [Tooltip("숨어 있던 위층 계단이 드러나는 소리")]
    [SerializeField] private AudioClip stageStairs;

    [Header("엔딩")]
    [Tooltip("현자가 혀로 플레이어를 붙잡는 소리")]
    [SerializeField] private AudioClip sageTongue;
    [Tooltip("토하기 전에 울렁거리는 소리")]
    [SerializeField] private AudioClip sageGag;
    [SerializeField] private AudioClip sageSpit;
    [Tooltip("두루마리를 펼치는 소리")]
    [SerializeField] private AudioClip paper;
    [Tooltip("엔딩 이름이 날아오는 소리")]
    [SerializeField] private AudioClip endingTitle;
    [SerializeField] private AudioClip endingClear;
    [SerializeField] private AudioClip endingPerfect;

    [Header("새 게임 인트로")]
    [Tooltip("암흑 화면에 글이 둥 하고 나오는 소리")]
    [SerializeField] private AudioClip introBoom;
    [Tooltip("마지막에 게임 타이틀이 나오는 더 큰 소리")]
    [SerializeField] private AudioClip introTitle;
    [Tooltip("낡은 영화 화면이 나오는 동안 반복하는 지지직 소리. 화면이 튀는 순간에 커진다.")]
    [SerializeField] private AudioClip introStatic;

    [Header("보관대, 가마솥")]
    [SerializeField] private AudioClip storagePut;
    [SerializeField] private AudioClip storageTake;
    [SerializeField] private AudioClip cookAdd;
    [SerializeField] private AudioClip cook;
    [Tooltip("조리하는 동안 반복")]
    [SerializeField] private AudioClip cookBoil;
    [SerializeField] private AudioClip cookDone;
    [SerializeField] private AudioClip serve;

    [Header("향신료 상자")]
    [SerializeField] private AudioClip chestOpen;

    [Header("안전 구역과 던전 사이의 창살 문")]
    [Tooltip("창살이 오르내리는 소리. 움직이는 시간이 이 소리의 길이를 따른다.")]
    [SerializeField] private AudioClip gate;

    [Header("목소리")]
    [SerializeField] private AudioClip sageSpeak;

    [Header("배경음악, 환경음")]
    [SerializeField] private string titleSceneName = "MainMenu";
    [SerializeField] private AudioClip titleMusic;
    [SerializeField] private AudioClip hubMusic;
    [SerializeField] private AudioClip dungeonMusic;
    [SerializeField] private AudioClip hubAmbience;
    [SerializeField] private AudioClip dungeonAmbience;
    [Tooltip("배경음악과 환경음이 바뀔 때 겹치는 시간(초)")]
    [SerializeField, Min(0f)] private float crossfadeTime = 1f;

    [Header("볼륨 그룹 (GameAudioMixer)")]
    [SerializeField] private AudioMixerGroup objectsOutput;
    [SerializeField] private AudioMixerGroup voiceOutput;
    [SerializeField] private AudioMixerGroup musicOutput;
    [SerializeField] private AudioMixerGroup ambienceOutput;

    public AudioClip CookBoil => cookBoil;
    public AudioClip GatherLoop => gatherLoop;
    public AudioClip EatLoop => eatLoop;
    public AudioClip IntroStatic => introStatic;

    public string TitleSceneName => titleSceneName;
    public AudioClip TitleMusic => titleMusic;
    public AudioClip HubMusic => hubMusic;
    public AudioClip JudgeRollMusic => judgeRollMusic;
    public AudioClip DungeonMusic => dungeonMusic;
    public AudioClip HubAmbience => hubAmbience;
    public AudioClip DungeonAmbience => dungeonAmbience;
    public float CrossfadeTime => crossfadeTime;

    public AudioMixerGroup ObjectsOutput => objectsOutput;
    public AudioMixerGroup MusicOutput => musicOutput;
    public AudioMixerGroup AmbienceOutput => ambienceOutput;

    public AudioClip GetClip(GameSound sound)
    {
        switch (sound)
        {
            case GameSound.Footstep: return footstep;
            case GameSound.Jump: return jump;
            case GameSound.Land: return land;
            case GameSound.Attack: return attack;
            case GameSound.StaffAttack: return staffAttack;
            case GameSound.Hit: return hit;
            case GameSound.DeathWolf: return deathWolf;
            case GameSound.DeathMerman: return deathMerman;
            case GameSound.DeathTreant: return deathTreant;
            case GameSound.Pickup: return pickup;
            case GameSound.ItemDrop: return itemDrop;
            case GameSound.StoragePut: return storagePut;
            case GameSound.StorageTake: return storageTake;
            case GameSound.CookAdd: return cookAdd;
            case GameSound.Cook: return cook;
            case GameSound.CookDone: return cookDone;
            case GameSound.Serve: return serve;
            case GameSound.Gate: return gate;
            case GameSound.SageSpeak: return sageSpeak;
            case GameSound.HurtScratch: return hurtScratch;
            case GameSound.HurtHarpoon: return hurtHarpoon;
            case GameSound.HurtFist: return hurtFist;
            case GameSound.GroanA: return groanA;
            case GameSound.GroanB: return groanB;
            case GameSound.GroanC: return groanC;
            case GameSound.GroanD: return groanD;
            case GameSound.SageEat: return sageEat;
            case GameSound.FailJingle: return failJingle;
            case GameSound.SageTaste: return sageTaste;
            case GameSound.SageDelight: return sageDelight;
            case GameSound.SageApprove: return sageApprove;
            case GameSound.SageNeutral: return sageNeutral;
            case GameSound.SageDisgust: return sageDisgust;
            case GameSound.SageAngry: return sageAngry;
            case GameSound.SageMixed: return sageMixed;
            case GameSound.StageClear: return stageClear;
            case GameSound.RewardAppear: return rewardAppear;
            case GameSound.RewardPick: return rewardPick;
            case GameSound.SageMunch: return sageMunch;
            case GameSound.ChestOpen: return chestOpen;
            case GameSound.SagePraise: return sagePraise;
            case GameSound.SageSnore: return sageSnore;
            case GameSound.StageStairs: return stageStairs;
            case GameSound.SageTongue: return sageTongue;
            case GameSound.SageGag: return sageGag;
            case GameSound.SageSpit: return sageSpit;
            case GameSound.Paper: return paper;
            case GameSound.EndingTitle: return endingTitle;
            case GameSound.EndingClear: return endingClear;
            case GameSound.EndingPerfect: return endingPerfect;
            case GameSound.IntroBoom: return introBoom;
            case GameSound.IntroTitle: return introTitle;
            default: return null;
        }
    }

    public AudioMixerGroup GetOutput(GameSound sound)
    {
        bool isVoice = sound == GameSound.SageSpeak || sound == GameSound.SageSnore ||
            sound >= GameSound.GroanA && sound <= GameSound.GroanD ||
            sound >= GameSound.SageDelight && sound <= GameSound.SageMixed;
        return isVoice ? voiceOutput : objectsOutput;
    }

    public static GameSoundSettings Load()
    {
        GameSoundSettings settings = Resources.Load<GameSoundSettings>(ResourcePath);

        if (settings == null)
            Debug.LogError($"[GameSoundSettings] Resources/{ResourcePath} 가 없습니다.");

        return settings;
    }
}
