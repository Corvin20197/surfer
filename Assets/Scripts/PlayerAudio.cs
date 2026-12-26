using UnityEngine;

public class PlayerAudio : MonoBehaviour
{
    public AudioSource audioSource;

    [Header("Player Clips")]
    public AudioClip coinClip;
    public AudioClip jumpClip;
    public AudioClip slideClip;
    public AudioClip laneSwitchClip;
    public AudioClip gameOverClip;

    [Header("Extra Clips")]
    public AudioClip powerUpClip;
    public AudioClip hitClip;

    [Range(0f, 1f)] public float volume = 0.8f;

    public void PlayCoin()
    {
        if (audioSource == null || coinClip == null) return;
        audioSource.pitch = Random.Range(0.95f, 1.08f);
        audioSource.PlayOneShot(coinClip, volume);
    }

    public void PlayJump()
    {
        if (audioSource == null || jumpClip == null) return;
        audioSource.pitch = Random.Range(0.96f, 1.04f);
        audioSource.PlayOneShot(jumpClip, volume);
    }

    public void PlaySlide()
    {
        if (audioSource == null || slideClip == null) return;
        audioSource.pitch = 1f;
        audioSource.PlayOneShot(slideClip, volume);
    }

    public void PlayLaneSwitch()
    {
        if (audioSource == null || laneSwitchClip == null) return;
        audioSource.pitch = Random.Range(0.95f, 1.05f);
        audioSource.PlayOneShot(laneSwitchClip, volume);
    }

    public void PlayGameOver()
    {
        if (audioSource == null || gameOverClip == null) return;
        audioSource.pitch = 1f;
        audioSource.PlayOneShot(gameOverClip, volume);
    }

    public void PlayPowerUp()
    {
        if (audioSource == null || powerUpClip == null) return;
        audioSource.pitch = 1f;
        audioSource.PlayOneShot(powerUpClip, volume);
    }

    public void PlayHit()
    {
        if (audioSource == null || hitClip == null) return;
        audioSource.pitch = Random.Range(0.92f, 1.06f);
        audioSource.PlayOneShot(hitClip, volume);
    }
}