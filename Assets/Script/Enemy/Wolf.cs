using UnityEngine;

public class Wolf : EnemyBase
{
    public override string DisplayName => "늑대";
    protected override GameSound DeathSound => GameSound.DeathWolf;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
