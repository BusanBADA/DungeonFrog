using UnityEngine;

public class Merman : EnemyBase
{
    public override string DisplayName => "어인";
    protected override GameSound DeathSound => GameSound.DeathMerman;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
