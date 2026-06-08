using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

public class CarController : MonoBehaviour
{
    private Rigidbody playerRB;
    public WheelMeshes wheelMeshes;
    public WheelColliders colliders;

    public HeadLight headlights;
    public WheelParticles wheelParticles;
    public GameObject smokePrefab;
    public GameObject tireTrail;

    public float moveInput;
    public float brakeInput;
    public float handbrakePower;
    public float steeringInput;
    
    public float motorPower;
    public float brakePower;
    private float _slipAngle;
    public float maxSlipAngle = 60f;
    public float _speed;
    private float _speedClamped;
    public float maxSpeed;
    public AnimationCurve steeringCurve;
    public Vector3 centerOfMass;
    public CameraController cameraController;
    public int isEngineRunning;

    public float RPM;
    public float minRedLine;
    public float redLine;
    public float maxRedLine;
    public float idleRPM;
    public TMP_Text rpmText;
    public TMP_Text gearText;
    public Transform rpmNeedle;
    public float minNeedleRotation;
    public float maxNeedleRotation;
    public int currentGear;

    public float[] gearRatios;
    public float differentialRatio;
    private float currentTorque;
    private float clutch;
    private float wheelRPM;
    public AnimationCurve hpToRPMCurve;
    private GearState _gearState;
    public float increaseGearRPM;
    public float decreaseGearRPM;
    public float changeGearTime;
    public bool isMechanical = false;
    public bool isEngineDied = false;
    public EngineAudio _engineAudio;

    public Material brakeMaterail;
    public Color brakingColor;
    public float brakeColorIntensity;

    private readonly Array keyCodes = Enum.GetValues(typeof(KeyCode));

    private void Start()
    {
        playerRB = gameObject.GetComponent<Rigidbody>();
        playerRB.centerOfMass = centerOfMass;
        InitiateParticles();
    }

    private void FixedUpdate()
    {
        PressedButton();
        rpmNeedle.rotation = Quaternion.Euler(0, 0, Mathf.Lerp(minNeedleRotation, maxNeedleRotation, RPM / (redLine)));
        rpmText.text = "RPM:" + RPM.ToString("0000");
        if (!isEngineDied || !_engineAudio.isEngineDead)
        {
            gearText.text = (_gearState == GearState.Neutral) ? "N" : (currentGear + 1).ToString();
        }
        else
        {
            gearText.text = "Engine died";
        }
        
        _speed = colliders.RRWheel.rpm*colliders.RRWheel.radius*2f*Mathf.PI/10f;
        _speedClamped = Mathf.Lerp(_speedClamped, _speed, Time.deltaTime);
        CheckInput();
        CheckParticles();
        ApplyBrake();
        ApplyMotor();
        ApplySteering();
        ApplyWheelPositions();
    }

    private void CheckInput()
    {
        moveInput = Input.GetAxis("Vertical");
        if (Mathf.Abs(moveInput) > 0 && isEngineRunning == 0)
        {
            StartCoroutine(GetComponent<EngineAudio>().StartEngine());
            _gearState = GearState.Running;
        }

        if (_gearState != GearState.Changing)
        {
            if (_gearState == GearState.Neutral)
            {
                clutch = 0;
                if (Mathf.Abs(moveInput) > 0)
                {
                    _gearState = GearState.Running;
                }
            }
            else
            {
                clutch = (Input.GetKey(KeyCode.X) || Input.GetKey(KeyCode.Joystick1Button5)) ? 0 : Mathf.Lerp(clutch, 1, Time.deltaTime);
            }
        }
        else
        {
            clutch = 0;
        }

        steeringInput = Input.GetAxis("Horizontal");
        _slipAngle = Vector3.Angle(transform.forward, playerRB.linearVelocity-transform.forward);
        if (_slipAngle < maxSlipAngle)
        {
            if (moveInput < 0)
            {
                brakeInput = Mathf.Abs(moveInput);
                moveInput = 0;
            }
            else
            {
                brakeInput = 0;
            }
        }
        else
        {
            brakeInput = 0;
        }
    }


    private void ApplyBrake()
    {
        foreach (var wheel in colliders.AllWheels)
        {
            float brakeFactor = Array.IndexOf(colliders.FrontWheels, wheel) != -1 ? 0.7f : 0.3f;
            wheel.brakeTorque = brakeInput * brakePower * brakeFactor;

            if (brakeMaterail)
            {
                if (brakeInput > 0)
                {
                    headlights.LeftBrakeHeadLight.intensity = 2.5f * Time.deltaTime;
                    headlights.RightBrakeHeadLight.intensity = 2.5f * Time.deltaTime;
                }
                else
                {
                    headlights.LeftBrakeHeadLight.intensity = 1f * Time.deltaTime;
                    headlights.RightBrakeHeadLight.intensity = 1f * Time.deltaTime;
                }
            }
        }

        if (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.Joystick1Button7))
        {
            brakeInput = 1f;
            foreach (var wheel in colliders.AllWheels)
            {
                wheel.brakeTorque = brakeInput * brakePower * handbrakePower;
            }
        }
    }

    private void ApplyMotor()
    {
        currentTorque = CalculateTorque();
        /*������� ����� �����, ������ ����� ���� ��������� ��������, ������ �� ������ �����*/
        foreach (var wheel in colliders.RearWheels)
        {
            wheel.motorTorque = currentTorque * moveInput;
        }
    }

    private float CalculateTorque()
    {
        float torque = 0;
        if (RPM < idleRPM + 200 && moveInput == 0 && currentGear == 0)
        {
            _gearState = GearState.Neutral;
        }

        if (!isMechanical)
        {
            if (_gearState == GearState.Running && clutch > 0)
            {
                if (RPM > increaseGearRPM)
                {
                    StartCoroutine(ChangeGear(1));
                }
                else if (RPM < increaseGearRPM)
                {
                    StartCoroutine(ChangeGear(-1));
                }
            }
        }
        else
        {
            if (_gearState == GearState.Running && clutch > 0)
            {
                if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.Joystick1Button4))
                {
                    StartCoroutine(ChangeGear(1));
                }
                else if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.Joystick1Button6))
                {
                    StartCoroutine(ChangeGear(-1));
                }
            }
        }
        
        if (isEngineRunning > 0)
        {

            if (clutch < 0.1f)
            {
                RPM = Mathf.Lerp(RPM, Mathf.Max(idleRPM, redLine*moveInput)+Random.Range(-50f, 50f), Time.deltaTime);            
            }
            else
            {
                //��� ������� ���� �������� ������, ���� ��� +, � �� *2 ��� RearWheel
                wheelRPM = Mathf.Abs((colliders.RRWheel.rpm + colliders.RLWheel.rpm)/2f)*gearRatios[currentGear] * differentialRatio;
                if (RPM > redLine)
                {
                    RPM -= RPM - redLine + 200;
                    if (moveInput == 0)
                    {
                        RPM = minRedLine - 1200;
                        brakeInput = 1f;
                    }
                }

                RPM = Mathf.Lerp(RPM, Mathf.Max(idleRPM - 100, wheelRPM), Time.deltaTime * 3f);
                
                if (RPM > maxRedLine || _engineAudio.isEngineDead)
                {
                    isEngineDied = true;
                    if (isEngineDied)
                    {
                        if (motorPower > 0) motorPower /= 1.2f;
                        else motorPower = 1f;

                        brakeInput = 1f;
                        brakePower *= 1.5f;
                        RPM = idleRPM;
                    }
                }

                torque = (hpToRPMCurve.Evaluate(RPM / redLine) * motorPower / RPM) * gearRatios[currentGear] * differentialRatio * 5252f * clutch;
            }         
        }
        return torque;
    }

    private void ApplySteering()
    {
        float steeringAngle = steeringInput * steeringCurve.Evaluate(_speed);
        
        if (!cameraController.IsMovingBackwards())
        {
            steeringAngle += Vector3.SignedAngle(transform.forward, playerRB.linearVelocity + transform.forward, Vector3.up);
        }

        steeringAngle = Mathf.Clamp(steeringAngle, -60f, 60f);

        foreach (var wheel in colliders.FrontWheels)
        {
            wheel.steerAngle = steeringAngle;
        }
    }

    private void ApplyWheelPositions()
    {
        foreach (var wheel in colliders.AllWheels)
        {
            UpdateWheel(wheel, wheelMeshes.AllWheels[Array.IndexOf(colliders.AllWheels, wheel)]);
        }
    }

    private void UpdateWheel(WheelCollider coll, MeshRenderer wheelMesh)
    {
        Quaternion rotation;
        Vector3 position;
        coll.GetWorldPose(out position, out rotation);
        wheelMesh.transform.position = position;
        wheelMesh.transform.rotation = rotation;
    }


    private void CheckParticles()
    {
        WheelHit[] wheelHits = new WheelHit[4];
        for (int i = 0; i < wheelHits.Length; i++)
        {
            colliders.AllWheels[i].GetGroundHit(out wheelHits[i]);
        }

        float slipAllowance = 0.2f;
        for (int i = 0; i < wheelHits.Length; i++)
        {
            if ((Mathf.Abs(wheelHits[i].sidewaysSlip) + Mathf.Abs(wheelHits[i].forwardSlip)) > slipAllowance && _speed > 80f)
            {
                wheelParticles.AllWheels[i].Play();
                wheelParticles.AllWheelsTrail[i].emitting = true;
            }
            else
            {
                wheelParticles.AllWheels[i].Stop();
                wheelParticles.AllWheelsTrail[i].emitting = false;
            }
        }
    }

    /*����� ���� �� �����, �� � ���� ��� ���������� null*/
    private void InitiateParticles()
    {
        if (smokePrefab)
        {
            wheelParticles.FLWheel = Instantiate(smokePrefab, colliders.FLWheel.transform.position - Vector3.up * colliders.FLWheel.radius, Quaternion.identity, colliders.FLWheel.transform)
            .GetComponent<ParticleSystem>();
            wheelParticles.FRWheel = Instantiate(smokePrefab, colliders.FRWheel.transform.position - Vector3.up * colliders.FLWheel.radius, Quaternion.identity, colliders.FRWheel.transform)
                .GetComponent<ParticleSystem>();
            wheelParticles.RLWheel = Instantiate(smokePrefab, colliders.RLWheel.transform.position - Vector3.up * colliders.FLWheel.radius, Quaternion.identity, colliders.RLWheel.transform)
                .GetComponent<ParticleSystem>();
            wheelParticles.RRWheel = Instantiate(smokePrefab, colliders.RRWheel.transform.position - Vector3.up * colliders.FLWheel.radius, Quaternion.identity, colliders.RRWheel.transform)
                .GetComponent<ParticleSystem>();
        }
        
        if (tireTrail)
        {
            wheelParticles.FLWheelTrail = Instantiate(tireTrail, colliders.FLWheel.transform.position - Vector3.up * colliders.FLWheel.radius, Quaternion.identity, colliders.FLWheel.transform)
            .GetComponent<TrailRenderer>();
            wheelParticles.FRWheelTrail = Instantiate(tireTrail, colliders.FRWheel.transform.position - Vector3.up * colliders.FLWheel.radius, Quaternion.identity, colliders.FRWheel.transform)
                .GetComponent<TrailRenderer>();
            wheelParticles.RLWheelTrail = Instantiate(tireTrail, colliders.RLWheel.transform.position - Vector3.up * colliders.FLWheel.radius, Quaternion.identity, colliders.RLWheel.transform)
                .GetComponent<TrailRenderer>();
            wheelParticles.RRWheelTrail = Instantiate(tireTrail, colliders.RRWheel.transform.position - Vector3.up * colliders.FLWheel.radius, Quaternion.identity, colliders.RRWheel.transform)
                .GetComponent<TrailRenderer>();
        }
    }

    //gas = Mathf.Clamp(moveInput, 0.5f, 1f)
    public float GetSpeedRatio() => _speedClamped * Mathf.Clamp(Mathf.Abs(moveInput), 0.5f, 1f) / maxSpeed;

    IEnumerator ChangeGear(int gearChange)
    {
        _gearState = GearState.CheckingChange;
        if (currentGear + gearChange >= 0)
        {
            if (!isMechanical)
            {
                //��������� ��������
                if (gearChange > 0)
                {
                    yield return new WaitForSeconds(0.7f);
                    if (RPM < increaseGearRPM || currentGear >= gearRatios.Length - 1)
                    {
                        _gearState = GearState.Running;
                        yield break;
                    }
                }

                //��������� ��������
                if (gearChange < 0)
                {
                    yield return new WaitForSeconds(0.1f);
                    if (RPM > decreaseGearRPM || currentGear <= 0)
                    {
                        _gearState = GearState.Running;
                        yield break;
                    }
                }
            }

            if (isMechanical)
            {
                //��������� ��������
                if (gearChange > 0)
                {
                    yield return new WaitForSeconds(0.7f);
                    if (currentGear >= gearRatios.Length - 1)
                    {
                        _gearState = GearState.Running;
                        yield break;
                    }
                }

                //��������� ��������
                if (gearChange < 0)
                {
                    yield return new WaitForSeconds(0.1f);
                    if (currentGear <= 0)
                    {
                        _gearState = GearState.Running;
                        yield break;
                    }
                }
            }

            _gearState = GearState.Changing;
            yield return new WaitForSeconds(changeGearTime);
            currentGear += gearChange;
        }

        if(_gearState != GearState.Neutral)
        _gearState = GearState.Running;
    }

    private void PressedButton()
    {
        if (Input.anyKeyDown)
        {
            foreach (KeyCode keyCode in keyCodes)
            {
                if (Input.GetKey(keyCode))
                {
                    Debug.Log("KeyCode down: " + keyCode);
                }
            }
        }
    }
}

[System.Serializable]
public class HeadLight
{
    public Light LeftFrontHeadLight;
    public Light RightFrontHeadLight;
    public Light LeftBrakeHeadLight;
    public Light RightBrakeHeadLight;

    public Light[] FrontHeadLight => new[] { LeftFrontHeadLight, RightFrontHeadLight };
    public Light[] BrakeHeadLight => new[] { LeftBrakeHeadLight, RightBrakeHeadLight };
}

[System.Serializable]
public class WheelColliders
{
    public WheelCollider FLWheel;
    public WheelCollider FRWheel;
    public WheelCollider RLWheel;
    public WheelCollider RRWheel;

    public WheelCollider[] FrontWheels => new[] { FLWheel, FRWheel };
    public WheelCollider[] RearWheels => new[] { RLWheel, RRWheel };
    public WheelCollider[] AllWheels => new[] { FLWheel, FRWheel, RLWheel, RRWheel };
}

[System.Serializable]
public class WheelMeshes
{
    public MeshRenderer FLWheel;
    public MeshRenderer FRWheel;
    public MeshRenderer RLWheel;
    public MeshRenderer RRWheel;

    public MeshRenderer[] FrontWheels => new[] { FLWheel, FRWheel };
    public MeshRenderer[] RearWheels => new[] { RLWheel, RRWheel };
    public MeshRenderer[] AllWheels => new[] { FLWheel, FRWheel, RLWheel, RRWheel };
}

[System.Serializable]
public class WheelParticles 
{
    public ParticleSystem FLWheel;
    public ParticleSystem FRWheel;
    public ParticleSystem RLWheel;
    public ParticleSystem RRWheel;

    public ParticleSystem[] FrontWheels => new[] { FLWheel, FRWheel };
    public ParticleSystem[] RearWheels => new[] { RLWheel, RRWheel };
    public ParticleSystem[] AllWheels => new[] { FLWheel, FRWheel, RLWheel, RRWheel };


    public TrailRenderer FLWheelTrail;
    public TrailRenderer FRWheelTrail;
    public TrailRenderer RLWheelTrail;
    public TrailRenderer RRWheelTrail;

    public TrailRenderer[] FrontWheelsTrail => new[] { FLWheelTrail, FRWheelTrail };
    public TrailRenderer[] RearWheelsTrail => new[] { RLWheelTrail, RRWheelTrail };
    public TrailRenderer[] AllWheelsTrail => new[] { FLWheelTrail, FRWheelTrail, RLWheelTrail, RRWheelTrail };
}

public enum GearState
{
    Neutral,
    Running,
    CheckingChange,
    Changing
}