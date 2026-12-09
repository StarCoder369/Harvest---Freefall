using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class TutorialManager : MonoBehaviour
{
    [Header("Tutorial")]
    [TextArea(2, 5)]
    public List<string> tutorialSteps = new List<string>();

    [Header("UI (Technically not, since the text is 3d object)")]
    public TMP_Text tutorialText;

    [Header("Animation")]
    [Min(0f)]
    public float fadeDuration = 0.5f;

    [Min(0f)]
    public float typingSpeed = 0.03f;

    public string sceneToLoad;

    private int currentStep;
    private bool isAnimating;
    private bool skipAnimation;
    private Coroutine tutorialCoroutine;
    private Color originalColor;

    private void Start()
    {
        if (tutorialText == null)
        {
            enabled = false;
            return;
        }

        if (tutorialSteps.Count == 0)
        {
            enabled = false;
            return;
        }

        originalColor = tutorialText.color;

        SetAlpha(0f);
        ShowStep(currentStep);
    }

    private void Update()
    {
        bool clicked = false;

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            clicked = true;
        }

        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            clicked = true;
        }

        if (!clicked)
            return;

        if (isAnimating)
        {
            skipAnimation = true;
        }
        else
        {
            NextStep();
        }
    }

    private void ShowStep(int index)
    {
        if (index < 0 || index >= tutorialSteps.Count)
        {
            return;
        }

        if (tutorialCoroutine != null)
        {
            StopCoroutine(tutorialCoroutine);
        }

        tutorialCoroutine = StartCoroutine(ShowStepRoutine(index));
    }

    private IEnumerator ShowStepRoutine(int index)
    {
        isAnimating = true;
        skipAnimation = false;

        string message = tutorialSteps[index];

        tutorialText.text = message;
        tutorialText.maxVisibleCharacters = 0;

        SetAlpha(0f);

        float typingDuration = message.Length * typingSpeed;
        float duration = Mathf.Max(fadeDuration, typingDuration);

        float timer = 0f;

        while (timer < duration && !skipAnimation)
        {
            timer += Time.deltaTime;

            float fadeProgress = fadeDuration > 0f ? Mathf.Clamp01(timer / fadeDuration) : 1f;

            float typingProgress = typingDuration > 0f ? Mathf.Clamp01(timer / typingDuration) : 1f;

            SetAlpha(fadeProgress);

            tutorialText.maxVisibleCharacters = Mathf.FloorToInt(message.Length * typingProgress);

            yield return null;
        }

        tutorialText.maxVisibleCharacters = int.MaxValue;
        SetAlpha(1f);

        isAnimating = false;
        tutorialCoroutine = null;
    }

    private void NextStep()
    {
        currentStep++;

        if (currentStep >= tutorialSteps.Count)
        {
            tutorialCoroutine = StartCoroutine(FadeOutAndFinish());
            return;
        }

        if (tutorialCoroutine != null)
        {
            StopCoroutine(tutorialCoroutine);
        }

        tutorialCoroutine = StartCoroutine(AdvanceRoutine());
    }

    private IEnumerator AdvanceRoutine()
    {
        isAnimating = true;
        skipAnimation = false;

        float timer = 0f;
        float startAlpha = tutorialText.color.a;

        while (timer < fadeDuration && !skipAnimation)
        {
            timer += Time.deltaTime;

            float progress = fadeDuration > 0f
                ? Mathf.Clamp01(timer / fadeDuration)
                : 1f;

            SetAlpha(Mathf.Lerp(startAlpha, 0f, progress));

            yield return null;
        }

        SetAlpha(0f);

        yield return ShowStepRoutine(currentStep);
    }

    private IEnumerator FadeOutAndFinish()
    {
        isAnimating = true;
        skipAnimation = false;

        float timer = 0f;
        float startAlpha = tutorialText.color.a;

        while (timer < fadeDuration && !skipAnimation)
        {
            timer += Time.deltaTime;

            float progress = fadeDuration > 0f ? Mathf.Clamp01(timer / fadeDuration) : 1f;

            SetAlpha(Mathf.Lerp(startAlpha, 0f, progress));

            yield return null;
        }

        SetAlpha(0f);
        tutorialText.text = "";

        isAnimating = false;
        tutorialCoroutine = null;

        SceneManager.LoadScene(sceneToLoad);
    }

    private void SetAlpha(float alpha)
    {
        Color color = originalColor;
        color.a = alpha;
        tutorialText.color = color;
    }
}