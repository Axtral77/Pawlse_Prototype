using System;
using UnityEngine;

public class PlayerCharacterLoader : MonoBehaviour
{
    public const string SelectedCharacterKey = "SelectedCharacter";
    public const string SelectedCharacterIndexKey = "SelectedCharacterIndex";

    [Header("Player Components")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator animator;

    [Header("Boy Character Assets")]
    [SerializeField] private Sprite boyDefaultSprite;
    [SerializeField] private RuntimeAnimatorController boyAnimatorController;

    [Header("Girl Character Assets")]
    [SerializeField] private Sprite girlDefaultSprite;
    [SerializeField] private RuntimeAnimatorController girlAnimatorController;

    private void Awake()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        ApplySelectedCharacter();
    }

    public void ApplySelectedCharacter()
    {
        bool useGirl = IsGirlSelected();

        Sprite targetSprite = useGirl ? girlDefaultSprite : boyDefaultSprite;
        RuntimeAnimatorController targetController = useGirl ? girlAnimatorController : boyAnimatorController;

        if (spriteRenderer != null && targetSprite != null)
        {
            spriteRenderer.sprite = targetSprite;
        }

        if (animator != null && targetController != null)
        {
            animator.runtimeAnimatorController = targetController;
            animator.Rebind();
            animator.Update(0f);
        }

        Debug.Log($"[PlayerCharacterLoader] Assigned {(useGirl ? "Girl" : "Boy")} character.");
    }

    public static bool IsGirlSelected()
    {
        if (PlayerPrefs.HasKey(SelectedCharacterKey))
        {
            string savedGender = PlayerPrefs.GetString(SelectedCharacterKey, "Boy");
            return string.Equals(savedGender, "Girl", StringComparison.OrdinalIgnoreCase);
        }

        return PlayerPrefs.GetInt(SelectedCharacterIndexKey, 0) == 1;
    }
}
