using UnityEngine;

[System.Serializable]
public class MusicConditions
{
    // So this can be used to for example, set a music a certain level while in Boss. 
    // Set PlayerInBoss, Equal, setVol.

    // Another case could be checking if player health is in between 10 and 30; 
    // PlayerHealth, In, minFloat=10, maxFloat=30, rangeOrSet=true(so range), 
    // then the code will make the vol go from min to max depending on health 
    // from min float to max float.

    public enum Conditions
    {
        PlayerSpikeDistance,
        PlayerInBoss,
        PlayerInCheckpoint,
        PlayerHealth
    }
    public enum ConditionSign
    {
        LessThan,
        MoreThan,
        Equal,
        NotEqual,
        In,
    }

    public Conditions condition = Conditions.PlayerHealth;
    public ConditionSign conditionSign = ConditionSign.Equal;

    // the volume will go from min to max depending on whats happening
    public bool rangeOrSet;
    public float minVolMult;
    public float maxVolMult;
    public float setVol;

    // Can be used for different things depending
    public float minFloat;
    public float maxFloat;


}

[System.Serializable]
public class Music
{
    public AudioSource musicSource;
    public float startingVol;

    public bool volChanges;
}

public class MusicManager : MonoBehaviour
{

}
