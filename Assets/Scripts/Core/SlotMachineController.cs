using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SlotMachineController : MonoBehaviour
{
    [Header("Symbols & Payouts")]
    [SerializeField] private List<SymbolInfo> symbols = new List<SymbolInfo>();

    [Header("Reels & Lever")]
    [SerializeField] private Reel[] reels;
    [SerializeField] private Image leverImage;
    [SerializeField] private Sprite leverUpSprite;

    [Header("HUD References")]
    [SerializeField] private Text balanceText;
    [SerializeField] private Text betText;
    [SerializeField] private Text winText;
    [SerializeField] private Button spinButton;
    [SerializeField] private Button betUpButton;
    [SerializeField] private Button betDownButton;
    [SerializeField] private Button paytableButton;
    [SerializeField] private GameObject paytablePanel;

    [Header("Audio")]
    [SerializeField] private SlotAudioPlayer audioPlayer;

    [Header("Economy")]
    [SerializeField] private int startingCredits = 1000;
    [SerializeField] private int minBet = 10;
    [SerializeField] private int maxBet = 100;
    [SerializeField] private int betStep = 10;

    private SlotMath slotMath;
    private int credits;
    private int currentBet;
    private int freeSpinsRemaining;
    private bool isRoundActive;
    private bool awaitingRefill;
    private RectTransform leverRect;

    private void Start()
    {
        slotMath = new SlotMath(symbols);
        credits = startingCredits;
        currentBet = minBet;

        Sprite initialSprite = symbols.Count > 0 ? symbols[0].sprite : null;
        for (int i = 0; i < reels.Length; i++)
            reels[i].Setup(symbols, initialSprite);

        SetupLeverPivot();

        spinButton.onClick.AddListener(OnSpinClicked);
        betUpButton.onClick.AddListener(() => ChangeBet(betStep));
        betDownButton.onClick.AddListener(() => ChangeBet(-betStep));

        if (paytableButton != null && paytablePanel != null)
            paytableButton.onClick.AddListener(() => paytablePanel.SetActive(!paytablePanel.activeSelf));

        RefreshHUD("READY TO SPIN!");
    }

    private void SetupLeverPivot()
    {
        if (leverImage == null) return;
        if (leverUpSprite != null)
        {
            leverImage.sprite = leverUpSprite;
            leverImage.SetNativeSize();
        }

        // Anchor pivot near the bottom base so pulling down keeps the socket stationary
        leverRect = leverImage.rectTransform;
        Vector2 oldPivot = leverRect.pivot;
        Vector2 size = leverRect.rect.size;
        Vector2 deltaPivot = new Vector2(0.5f, 0.15f) - oldPivot;
        leverRect.pivot = new Vector2(0.5f, 0.15f);
        leverRect.anchoredPosition += new Vector2(deltaPivot.x * size.x, deltaPivot.y * size.y);
    }

    private void Update()
    {
        if (isRoundActive || Keyboard.current == null) return;

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
            OnSpinClicked();
        else if (Keyboard.current.rKey.wasPressedThisFrame && credits < minBet)
            RefillCredits();
    }

    private void ChangeBet(int delta)
    {
        if (isRoundActive || freeSpinsRemaining > 0) return;
        currentBet = Mathf.Clamp(currentBet + delta, minBet, maxBet);
        RefreshHUD(winText.text);
    }

    public void OnSpinClicked()
    {
        if (isRoundActive) return;

        if (awaitingRefill)
        {
            RefillCredits();
            return;
        }

        bool usingFreeSpin = freeSpinsRemaining > 0;
        if (usingFreeSpin)
        {
            freeSpinsRemaining--;
        }
        else
        {
            if (credits < currentBet)
            {
                if (credits < minBet)
                {
                    awaitingRefill = true;
                    SetSpinButtonLabel("REFILL");
                    winText.text = "OUT OF CREDITS! CLICK REFILL OR PRESS R";
                }
                else
                {
                    winText.text = "LOWER YOUR BET TO SPIN!";
                }
                return;
            }
            credits -= currentBet;
        }

        if (audioPlayer != null) audioPlayer.PlaySpin();

        int multiplier = usingFreeSpin ? 2 : 1;
        SpinOutcome outcome = slotMath.GenerateSpin(reels.Length, currentBet, multiplier);
        StartCoroutine(RunSpinSequence(outcome, usingFreeSpin));
    }

    private void RefillCredits()
    {
        credits = startingCredits;
        currentBet = minBet;
        awaitingRefill = false;
        SetSpinButtonLabel("SPIN");
        RefreshHUD("CREDITS REFILLED! GOOD LUCK!");
    }

    private IEnumerator RunSpinSequence(SpinOutcome outcome, bool wasFreeSpin)
    {
        isRoundActive = true;
        SetControlsInteractable(false);
        winText.text = wasFreeSpin ? $"FREE SPIN (2X)! ({freeSpinsRemaining} LEFT)" : "SPINNING...";

        StartCoroutine(AnimateLeverPull());

        for (int i = 0; i < reels.Length; i++)
            reels[i].StartSpin();

        yield return new WaitForSeconds(0.9f);

        // Stop reels sequentially from left to right
        int stoppedCount = 0;
        for (int i = 0; i < reels.Length; i++)
        {
            reels[i].StopAt(outcome.symbols[i], () =>
            {
                stoppedCount++;
                if (audioPlayer != null) audioPlayer.PlayReelStop();
            });
            yield return new WaitForSeconds(0.32f);
        }

        while (stoppedCount < reels.Length)
            yield return null;

        ResolveOutcome(outcome);
        isRoundActive = false;
        SetControlsInteractable(true);
    }

    private IEnumerator AnimateLeverPull()
    {
        if (leverRect == null) yield break;

        float downTime = 0.14f;
        float upTime = 0.22f;
        float elapsed = 0f;

        while (elapsed < downTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / downTime;
            leverRect.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.35f, t), 1f);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < upTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / upTime;
            leverRect.localScale = new Vector3(1f, Mathf.Lerp(0.35f, 1f, t), 1f);
            yield return null;
        }

        leverRect.localScale = Vector3.one;
    }

    private void ResolveOutcome(SpinOutcome outcome)
    {
        if (outcome.IsWin)
        {
            credits += outcome.winAmount;
            freeSpinsRemaining += outcome.awardedFreeSpins;

            if (audioPlayer != null) audioPlayer.PlayWin(outcome.isJackpot);

            for (int i = 0; i < reels.Length; i++)
                reels[i].PulseCenterSymbol();

            string status = outcome.isJackpot
                ? $"JACKPOT! +{outcome.winAmount} CREDITS!"
                : $"WIN! +{outcome.winAmount} CREDITS!";

            if (outcome.awardedFreeSpins > 0)
                status += $" +{outcome.awardedFreeSpins} FREE SPINS!";

            RefreshHUD(status);
        }
        else if (credits < minBet && freeSpinsRemaining == 0)
        {
            awaitingRefill = true;
            SetSpinButtonLabel("REFILL");
            RefreshHUD("OUT OF CREDITS! CLICK REFILL OR PRESS R");
        }
        else
        {
            string status = freeSpinsRemaining > 0
                ? $"FREE SPINS LEFT: {freeSpinsRemaining}"
                : "NO WIN - TRY AGAIN!";
            RefreshHUD(status);
        }
    }

    private void SetSpinButtonLabel(string label)
    {
        Text btnText = spinButton.GetComponentInChildren<Text>();
        if (btnText != null) btnText.text = label;
    }

    private void SetControlsInteractable(bool state)
    {
        spinButton.interactable = state;
        betUpButton.interactable = state && freeSpinsRemaining == 0;
        betDownButton.interactable = state && freeSpinsRemaining == 0;
    }

    private void RefreshHUD(string message)
    {
        balanceText.text = $"CREDITS: {credits}";
        betText.text = freeSpinsRemaining > 0 ? $"FREE: {freeSpinsRemaining}" : $"BET: {currentBet}";
        winText.text = message;
    }
}
