using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LanguageItemUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI m_languageTXT;
    [SerializeField] private Image m_selectedGO;
    [SerializeField] private Button m_button;


    [SerializeField] private Sprite m_selectedSprite;
    [SerializeField] private Sprite m_unselectedSprite;
    private int m_index;
    private System.Action<int> m_onClick;

    public void Setup(int index, string languageName, bool isSelected, System.Action<int> onClick)
    {
        m_index = index;
        m_onClick = onClick;

        m_languageTXT.text = languageName;
        m_selectedGO.sprite = isSelected ? m_selectedSprite : m_unselectedSprite;

        m_button.onClick.RemoveAllListeners();
        m_button.onClick.AddListener(() =>
        {
            m_onClick?.Invoke(m_index);
        });
    }

    public void SetSelected(bool selected)
    {
        m_selectedGO.sprite = selected ? m_selectedSprite : m_unselectedSprite;
    }
}