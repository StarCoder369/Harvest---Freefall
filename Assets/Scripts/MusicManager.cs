using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class MusicConditions
{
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
        In
    }

    public Conditions condition = Conditions.PlayerHealth;
    public ConditionSign conditionSign = ConditionSign.Equal;

    // Set volume/use a range instead
    public bool rangeOrSet;

    public float minVolMult = 0f;
    public float maxVolMult = 1f;
    public float setVol = 1f;

    // Values used for the comparison and the ranges.
    public float minFloat;
    public float maxFloat;
}

[System.Serializable]
public class Music
{
    public AudioSource musicSource;

    [Range(0f, 1f)]
    public float startingVol = 1f;

    public bool volChanges = true;

    public List<MusicConditions> conditions = new List<MusicConditions>();
}

public class MusicManager : MonoBehaviour
{
    public List<Music> musicTracks = new List<Music>();

    [Header("Settings")]
    public float volumeChangeSpeed = 2f;

    private void Update()
    {
        foreach (Music music in musicTracks)
        {
            if (music.musicSource == null)
                continue;

            UpdateMusic(music);
        }
    }

    private void UpdateMusic(Music music)
    {
        // No conditions will use starting vol.
        if (music.conditions.Count == 0)
        {
            SetVolume(music, music.startingVol);
            return;
        }

        bool allConditionsMet = true;
        float targetVolume = music.startingVol;

        foreach (MusicConditions condition in music.conditions)
        {
            float conditionValue = GetConditionValue(condition.condition);

            bool conditionMet = CheckCondition(
                condition,
                conditionValue
            );

            if (!conditionMet)
            {
                allConditionsMet = false;
                break;
            }

            // Calculated the mult when using starting range.
            if (condition.rangeOrSet)
            {
                float rangeValue = Mathf.InverseLerp(condition.minFloat, condition.maxFloat, conditionValue);

                targetVolume = Mathf.Lerp(condition.minVolMult, condition.maxVolMult, rangeValue);
            }
            else
            {
                targetVolume = condition.setVol;
            }
        }

        // Returns to starting vol if conditions aren't met
        if (!allConditionsMet)
        {
            targetVolume = music.startingVol;
        }

        SetVolume(music, targetVolume);
    }

    private bool CheckCondition(
        MusicConditions condition,
        float value
    )
    {
        switch (condition.conditionSign)
        {
            case MusicConditions.ConditionSign.LessThan:
                return value < condition.minFloat;

            case MusicConditions.ConditionSign.MoreThan:
                return value > condition.minFloat;

            case MusicConditions.ConditionSign.Equal:
                return Mathf.Approximately(value, condition.minFloat);

            case MusicConditions.ConditionSign.NotEqual:
                return !Mathf.Approximately(value, condition.minFloat);

            case MusicConditions.ConditionSign.In:
                return value >= condition.minFloat &&
                       value <= condition.maxFloat;
        }

        return false;
    }

    private void SetVolume(Music music, float targetVolume)
    {
        if (!music.volChanges)
        {
            music.musicSource.volume = targetVolume;
            return;
        }

        music.musicSource.volume = Mathf.MoveTowards(
            music.musicSource.volume,
            targetVolume,
            volumeChangeSpeed * Time.deltaTime
        );
    }

    private float GetConditionValue(MusicConditions.Conditions condition)
    {
        // These are placeholders for now. Will replace them with the actual things later.

        switch (condition)
        {
            case MusicConditions.Conditions.PlayerSpikeDistance:
                return 0f;

            case MusicConditions.Conditions.PlayerInBoss:
                return 0f;

            case MusicConditions.Conditions.PlayerInCheckpoint:
                return 0f;

            case MusicConditions.Conditions.PlayerHealth:
                return 100f;
        }

        return 0f;
    }
}
