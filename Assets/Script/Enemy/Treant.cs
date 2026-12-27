using UnityEngine;

public class Treant : EnemyBase
{
    public override string DisplayName => "걷는 나무";
    protected override GameSound DeathSound => GameSound.DeathTreant;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
