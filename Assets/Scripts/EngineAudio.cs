using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EngineAudio : MonoBehaviour
{
    public AudioSource runningSound;
    public float runningMaxVolume;
    public float runningMaxPitch;
    public AudioSource reverseSound;
    public float reverseMaxVolume = 0.2f;
    public float reverseMaxPitch;
    public AudioSource idleSound;
    public float idleMaxVolume;
    private float _speedRatio;
    private float _revLimiter;
    public float LimiterSound = 1f;
    public float LimiterFrequency = 3f;
    public float LimiterEngage = 0.8f;
    public bool isEngineRunning = false;

    public AudioSource startingSound;
    public AudioSource maxRevSound;
    public float maxRevMaxVolume;
    public float maxRevMaxPitch;

    public AudioSource engineDiedSound;
    public AudioSource engineNotStartSound;

    private CarController _carController;
    private bool isPlayed = false;
    public bool isEngineDead = false;

    void Start()
    {
        _carController = GetComponent<CarController>();
        idleSound.volume = 0f;
        runningSound.volume = 0f;
        reverseSound.volume = 0f;
        maxRevSound.volume = 0f;
        engineDiedSound.volume = 0f;
        engineNotStartSound.volume = 0f;
    }

    
    void Update()
    {
        if (maxRevSound.pitch >= 1.03 || _carController.isEngineDied)
        {
            isEngineDead = true;
            
            idleSound.volume = 0f;
            runningSound.volume = 0f;
            reverseSound.volume = 0f;
            maxRevSound.volume = 0f;

            if (!isPlayed)
            {
                engineDiedSound.volume = 1f;
                engineDiedSound.Play();
            }


            if (_carController.moveInput > 0 && !engineDiedSound.isPlaying)
            {
                StartCoroutine(DelayedAction());
            }

            isPlayed = true;
        }

        float speedSign = 0;
        if (_carController)
        {
            speedSign = Mathf.Sign(_carController.GetSpeedRatio());
            _speedRatio = Mathf.Abs(_carController.GetSpeedRatio());
        }

        if (_carController.RPM >= _carController.minRedLine)
        {
            maxRevSound.volume = Mathf.Lerp(0.1f, idleMaxVolume, _speedRatio);
            maxRevSound.pitch = Mathf.Lerp(maxRevSound.pitch, Mathf.Lerp(0.3f, maxRevMaxPitch, _speedRatio) + _revLimiter, Time.deltaTime);
        }
        else
        {
            maxRevSound.volume = 0f;
            maxRevSound.pitch = 0f;
        }


        if (isEngineRunning && !_carController.isEngineDied)
        {
            idleSound.volume = Mathf.Lerp(0.1f, idleMaxVolume, _speedRatio);
            if (speedSign > 0f)
            {
                reverseSound.volume = 0; 
                runningSound.volume = Mathf.Lerp(0.3f, runningMaxVolume, _speedRatio);
                runningSound.pitch = Mathf.Lerp(runningSound.pitch, Mathf.Lerp(0.3f, runningMaxPitch, _speedRatio) + _revLimiter, Time.deltaTime);
            }
            else
            {
                idleSound.volume = 0f;
                runningSound.volume = 0;
                reverseSound.volume = Mathf.Lerp(0f, reverseMaxVolume, _speedRatio);
                reverseSound.pitch = Mathf.Lerp(reverseSound.pitch, Mathf.Lerp(0.3f, reverseMaxPitch, _speedRatio) + _revLimiter, Time.deltaTime);
            }
        }
        else
        {
            idleSound.volume = 0f;
            runningSound.volume = 0f;
        }       
    }

    public IEnumerator StartEngine()
    {
        startingSound.Play();
        _carController.isEngineRunning = 1;
        yield return new WaitForSeconds(0.6f);
        isEngineRunning = true;
        yield return new WaitForSeconds(0.4f);
        _carController.isEngineRunning = 2;
    }

    IEnumerator DelayedAction()
    {
        engineNotStartSound.volume = 1f;
        engineNotStartSound.Play();
        yield return new WaitForSeconds(11f);
    }
}