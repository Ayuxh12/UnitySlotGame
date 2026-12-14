using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Reel : MonoBehaviour
{
    [SerializeField] private float spinSpeed = 1650f;
    [SerializeField] private float symbolSpacing = 125f;

    private readonly List<Image> slots = new List<Image>();
    private List<SymbolInfo> symbolPool;
    private bool isSpinning;

    public bool IsSpinning => isSpinning;

    public void Setup(List<SymbolInfo> symbols, Sprite initialSprite)
    {
        symbolPool = symbols;

        for (int i = transform.childCount - 1; i >= 0; i--)
            Destroy(transform.GetChild(i).gameObject);
        slots.Clear();

        RectTransform rt = GetComponent<RectTransform>();
        float size = Mathf.Min(rt.rect.width, rt.rect.height) * 0.8f;
        if (size <= 0f) size = 88f;

        // Spawn 3 stacked symbols (top, center, bottom) so vertical wrapping never shows gaps
        for (int i = 0; i < 3; i++)
        {
            GameObject go = new GameObject($"Slot_{i}", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);

            RectTransform slotRect = go.GetComponent<RectTransform>();
            slotRect.sizeDelta = new Vector2(size, size);
            slotRect.anchoredPosition = new Vector2(0f, (1 - i) * symbolSpacing);

            Image img = go.GetComponent<Image>();
            img.sprite = initialSprite;
            img.preserveAspect = true;
            slots.Add(img);
        }
    }

    public void StartSpin()
    {
        StopAllCoroutines();
        isSpinning = true;
    }

    public void StopAt(SymbolInfo targetSymbol, Action onStopped)
    {
        StartCoroutine(StopRoutine(targetSymbol, onStopped));
    }

    private void Update()
    {
        if (!isSpinning) return;

        float step = spinSpeed * Time.deltaTime;
        for (int i = 0; i < slots.Count; i++)
        {
            RectTransform rt = slots[i].rectTransform;
            Vector2 pos = rt.anchoredPosition;
            pos.y -= step;

            // Wrap bottom symbol back to the top with a fresh random sprite
            if (pos.y < -symbolSpacing * 1.5f)
            {
                pos.y += symbolSpacing * slots.Count;
                slots[i].sprite = symbolPool[UnityEngine.Random.Range(0, symbolPool.Count)].sprite;
            }

            rt.anchoredPosition = pos;
        }
    }

    private IEnumerator StopRoutine(SymbolInfo targetSymbol, Action onStopped)
    {
        isSpinning = false;

        // Place target symbol cleanly at center (slots[1]) and flanking symbols above/below
        slots[0].sprite = symbolPool[UnityEngine.Random.Range(0, symbolPool.Count)].sprite;
        slots[1].sprite = targetSymbol.sprite;
        slots[2].sprite = symbolPool[UnityEngine.Random.Range(0, symbolPool.Count)].sprite;

        float overshoot = -24f;
        float duration = 0.16f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            // Ease-out bounce back into center
            float offset = Mathf.Sin(t * Mathf.PI) * overshoot;
            ApplyPositions(offset);
            yield return null;
        }

        ApplyPositions(0f);
        onStopped?.Invoke();
    }

    private void ApplyPositions(float centerOffset)
    {
        slots[0].rectTransform.anchoredPosition = new Vector2(0f, symbolSpacing + centerOffset);
        slots[1].rectTransform.anchoredPosition = new Vector2(0f, centerOffset);
        slots[2].rectTransform.anchoredPosition = new Vector2(0f, -symbolSpacing + centerOffset);
    }

    public void PulseCenterSymbol()
    {
        if (slots.Count > 1)
            StartCoroutine(PulseRoutine(slots[1].rectTransform));
    }

    private IEnumerator PulseRoutine(RectTransform target)
    {
        Vector3 baseScale = Vector3.one;
        Vector3 popScale = new Vector3(1.22f, 1.22f, 1f);
        float duration = 0.35f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Sin((elapsed / duration) * Mathf.PI);
            target.localScale = Vector3.Lerp(baseScale, popScale, t);
            yield return null;
        }

        target.localScale = baseScale;
    }
}
