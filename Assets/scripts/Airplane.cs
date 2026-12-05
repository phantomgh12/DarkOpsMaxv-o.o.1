using System;
using System.Collections;
using UnityEngine;

public class Airplane : MonoBehaviour
{
    private Transform rider;
    private AudioSource engineAudio;
    private AudioClip engineClip;
    private Coroutine flightRoutine;
    private bool flyAway;
    private Vector3 flightVelocity;

    private void Update()
    {
        if (flyAway)
        {
            transform.position += flightVelocity * Time.deltaTime;
        }
    }

    public void BeginFlight(
        Transform player,
        Vector3 startPosition,
        Vector3 endPosition,
        float duration,
        Action onFlightComplete)
    {
        if (player == null)
        {
            Debug.LogError("The airplane cannot start without a player rider.", this);
            return;
        }

        if (duration <= 0f)
        {
            Debug.LogError("The airplane flight duration must be greater than zero.", this);
            return;
        }

        rider = player;
        CharacterController riderController = rider.GetComponent<CharacterController>();
        if (riderController != null)
        {
            riderController.enabled = false;
        }

        transform.position = startPosition;
        transform.rotation = Quaternion.LookRotation(endPosition - startPosition, Vector3.up);
        flightVelocity = (endPosition - startPosition) / duration;
        rider.SetParent(transform, true);
        rider.SetPositionAndRotation(
            transform.position - transform.forward * 2f + Vector3.down * 4f,
            transform.rotation);

        StartEngineSound();
        if (flightRoutine != null)
        {
            StopCoroutine(flightRoutine);
        }

        flightRoutine = StartCoroutine(FlyToDropPoint(startPosition, endPosition, duration, onFlightComplete));
    }

    public Vector3 EjectRider()
    {
        if (rider == null)
        {
            return Vector3.zero;
        }

        if (flightRoutine != null)
        {
            StopCoroutine(flightRoutine);
            flightRoutine = null;
        }

        rider.SetParent(null, true);
        rider = null;
        flyAway = true;
        if (engineClip != null && engineAudio != null)
        {
            engineAudio.PlayOneShot(engineClip);
        }

        return flightVelocity;
    }

    private IEnumerator FlyToDropPoint(
        Vector3 startPosition,
        Vector3 endPosition,
        float duration,
        Action onFlightComplete)
    {
        float elapsed = 0f;
        Vector3 direction = (endPosition - startPosition).normalized;
        Quaternion flightRotation = Quaternion.LookRotation(direction, Vector3.up);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float amount = Mathf.Clamp01(elapsed / duration);
            transform.position = Vector3.Lerp(startPosition, endPosition, amount);
            transform.rotation = flightRotation;
            yield return null;
        }

        transform.position = endPosition;
        flightRoutine = null;
        onFlightComplete?.Invoke();
    }

    private void StartEngineSound()
    {
        engineAudio = GetComponent<AudioSource>();
        if (engineAudio == null)
        {
            engineAudio = gameObject.AddComponent<AudioSource>();
        }

        engineClip = CreateEngineSound();
        engineAudio.playOnAwake = false;
        engineAudio.loop = false;
        engineAudio.spatialBlend = 1f;
        engineAudio.rolloffMode = AudioRolloffMode.Logarithmic;
        engineAudio.minDistance = 12f;
        engineAudio.maxDistance = 140f;
        engineAudio.dopplerLevel = 0.6f;
        engineAudio.volume = 0.8f;
        engineAudio.PlayOneShot(engineClip);
    }

    private void OnDestroy()
    {
        if (engineClip != null)
        {
            Destroy(engineClip);
        }
    }

    private static AudioClip CreateEngineSound()
    {
        const int sampleRate = 22050;
        const float duration = 4.5f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < samples.Length; i++)
        {
            float time = (float)i / sampleRate;
            float fadeIn = Mathf.Clamp01(time / 0.45f);
            float fadeOut = Mathf.Clamp01((duration - time) / 0.55f);
            float modulation = 0.78f + 0.22f * Mathf.Sin(2f * Mathf.PI * 3.2f * time);
            float engine = Mathf.Sin(2f * Mathf.PI * 58f * time) * 0.55f +
                           Mathf.Sin(2f * Mathf.PI * 116f * time) * 0.3f +
                           Mathf.Sin(2f * Mathf.PI * 174f * time) * 0.15f;
            samples[i] = engine * modulation * fadeIn * fadeOut * 0.17f;
        }

        AudioClip clip = AudioClip.Create("Airplane Engine (4.5s)", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}