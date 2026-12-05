using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SkillRouletteUI : MonoBehaviour
{
    public static SkillRouletteUI Instance { get; private set; }

    [Header("Referensi UI")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private Image displayIcon;
    [SerializeField] private TextMeshProUGUI displayText;

    [Header("Data Visual")]
    [SerializeField] private Sprite[] skillIcons;
    [SerializeField] private string[] skillNames;

    private void Awake()
    {
        Instance = this;
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    public IEnumerator PlayRoulette(SkillType finalSkill, float duration)
    {
        if (panelRoot == null) yield break;

        panelRoot.SetActive(true);
        float elapsed = 0f;
        float interval = 0.06f; // Kecepatan awal putaran slot
        int index = 0;
        int totalSkills = System.Enum.GetValues(typeof(SkillType)).Length;

        // Efek mengacak gambar cepat lalu melambat di akhir
        while (elapsed < duration * 0.8f)
        {
            UpdateVisual(index);
            index = (index + 1) % totalSkills;

            yield return new WaitForSeconds(interval);
            elapsed += interval;
            interval = Mathf.Lerp(0.06f, 0.22f, elapsed / (duration * 0.8f));
        }

        // Tampilkan hasil akhir dan tahan sebentar sebelum UI ditutup
        UpdateVisual((int)finalSkill);
        yield return new WaitForSeconds(duration * 0.2f);

        panelRoot.SetActive(false);
    }

    private void UpdateVisual(int skillIndex)
    {
        if (skillIcons != null && skillIndex < skillIcons.Length && displayIcon != null)
            displayIcon.sprite = skillIcons[skillIndex];

        if (skillNames != null && skillIndex < skillNames.Length && displayText != null)
            displayText.text = skillNames[skillIndex];
    }
}