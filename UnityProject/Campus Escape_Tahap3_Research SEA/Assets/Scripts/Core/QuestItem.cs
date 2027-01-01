using UnityEngine;

public enum QuestItemType
{
    MainQuest,
    SideQuest
}

[RequireComponent(typeof(CircleCollider2D))]
public class QuestItem : MonoBehaviour
{
    [Header("Objective Type")]
    public QuestItemType itemType = QuestItemType.MainQuest;

    private void Start()
    {
        if (GameManager.Instance == null) return;

        if (itemType == QuestItemType.MainQuest && GameManager.Instance.hasQuestItem)
            gameObject.SetActive(false);
        else if (itemType == QuestItemType.SideQuest && GameManager.Instance.hasSideQuestItem)
            gameObject.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        if (GameManager.Instance != null)
        {
            if (itemType == QuestItemType.MainQuest)
                GameManager.Instance.CollectQuestItem();
            else
                GameManager.Instance.CollectSideQuestItem();
        }

        gameObject.SetActive(false);
    }
}
