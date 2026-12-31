// 参考: Nebula on the Ship
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TownOfHost.Modules;
using TownOfHost.Modules.ClientOptions;
using UnityEngine;

namespace TownOfHost.Patches;

[HarmonyPatch]
public static class PlayerParticlePatch
{
    /// <summary>
    /// DraggablePlayerParticle をIL2CPPに登録できなかった(他Modとの型名の重複など)ときにtrue。<br/>
    /// IL2CPP側に型が存在しないため、メニューのクルーメイトのドラッグ・投げ機能は無効になる。
    /// </summary>
    internal static bool DraggableParticleInjectionFailed { get; set; }

    [HarmonyPatch(typeof(PlayerParticles), nameof(PlayerParticles.Start))]
    [HarmonyPrefix]
    public static bool PlayerParticlesStartPrefix(PlayerParticles __instance)
    {
        return ModFeatures.MainMenuCrewmates.IsEnabled();
    }

    [HarmonyPatch(typeof(PlayerParticles), nameof(PlayerParticles.PlacePlayer))]
    [HarmonyPostfix]
    public static void PlacePlayerPostfix(PlayerParticle part)
    {
        if (!ModFeatures.MainMenuCrewmates.IsEnabled() || part == null) return;
        if (!ModFeatures.MainMenuCrewmatesDragAndThrow.IsEnabled()) return;
        // IL2CPPに登録できていない型はGetComponent/AddComponentできない(例外になる)ので、ドラッグ機能は無効
        if (DraggableParticleInjectionFailed) return;

        if (!part.GetComponent<DraggablePlayerParticle>())
        {
            part.gameObject.AddComponent<DraggablePlayerParticle>();
        }

        if (Event.April || ModCompatibilityChecker.HasOtherMods())
        {
            PlayerMaterial.SetColors(11, part.myRend);
        }
    }

    [HarmonyPatch(typeof(PlayerParticle), nameof(PlayerParticle.Update))]
    [HarmonyPrefix]
    public static bool ParticleUpdatePrefix(PlayerParticle __instance)
    {
        if (!ModFeatures.MainMenuCrewmates.IsEnabled()) return true;

        // IL2CPPに登録できていない型はGetComponentできない(例外になる)。その場合はこのコンポーネントは1つも存在しないので何もしない
        if (DraggableParticleInjectionFailed) return true;

        if (ModFeatures.MainMenuCrewmatesDragAndThrow.IsEnabled())
        {
            if (__instance.TryGetComponent<DraggablePlayerParticle>(out var draggable))
            {
                return draggable.CustomUpdate();
            }
        }
        else if (__instance.TryGetComponent<DraggablePlayerParticle>(out var draggable))
        {
            Object.Destroy(draggable);
        }

        return true;
    }
}

public sealed class DraggablePlayerParticle : MonoBehaviour
{
    private const float RandomRange = 3.5f;
    private const float SeparationDistanceSqr = 1.5f * 1.5f;
    private const float SeparationWeight = 2.0f;
    private const float TurnSpeed = 30f;
    private const float AdditionalScale = 0.3f;

    private const float SmoothTime = 0.08f;
    private const float ThrowMultiplier = 0.8f;
    private const float MaxThrowSpeed = 5f;
    private const float AngularSensitivity = 90f;
    private const float ShiftAngularMultiplier = 3.5f;

    private const float ScaleSensitivity = 0.05f;
    private const float MinScale = 0.2f;
    private const float MaxScale = 0.6f;

    private const float MinAngularVelocity = 20f;
    private const float MaxAngularVelocity = 420f;
    private const float FastDecayRate = 600f;
    private const float NormalDecayRate = 180f;

    public const float Bounciness = 0.35f;
    private const float CollisionDamping = 0.75f;
    private const float SpinPushInfluence = 0.05f;
    private const float MaxSpinPushBonus = 2.0f;

    private const float MinMoveSpeed = 1.2f;
    private const float SpeedRecovery = 0.5f;

    private const float RandomTorqueForce = 25f;
    private const float NoiseFrequency = 0.8f;
    private const float NoiseStrength = 45f;

    private const float DoubleClickTimeThreshold = 0.3f;
    private const float DoubleClickPosThresholdSqr = 400f;

    private const float HighSpinThreshold = 300f;
    private const float HighSpinBounceMultiplier = 2.5f;
    private const float HighSpinCollisionDamping = 0.5f;
    private const float HighSpinAngularDecayMultiplier = 0.6f;

    private const float DuplicateDragThreshold = 0.15f;

    private const float ScaleBounceSensitivity = 0.8f;
    private const float MinScaleRatio = 0.3f;
    private const float MaxScaleRatio = 3.0f;

    private static readonly List<DraggablePlayerParticle> ActiveParticles = new();
    private static float _lastClickTime;
    private static Vector3 _lastClickMousePos;
    private static int _lastCheckedFrame = -1;

    private static readonly FieldInfo LastCameraField = AccessTools.Field(typeof(PlayerParticle), "lastCamera");
    private static readonly FieldInfo OwnerPoolField = AccessTools.Field(typeof(PlayerParticle), "OwnerPool");
    private static PhysicsMaterial2D _sharedMaterial;

    private PlayerParticle _particle;
    private SpriteRenderer _renderer;
    private CircleCollider2D _collider;
    private Rigidbody2D _rb;
    private Camera _camera;

    private Color _originalColor;
    private Vector2 _targetPos;
    private Vector3 _dragTargetPos;
    private Vector3 _dragVelocityRef;
    private bool _isDragging;

    private bool _isMovingToClickTarget;
    private Vector3 _clickTargetPos;
    private Vector3 _clickMoveVelocityRef;

    private float _noiseSeed;
    private bool _isKinematicLocked;

    private bool _isRightClicking;
    private bool _isRightDragging;
    private GameObject _ghostObject;
    private SpriteRenderer _ghostRenderer;
    private Vector3 _rightClickStartPos;

    private void OnEnable() => ActiveParticles.Add(this);

    private void OnDisable()
    {
        ActiveParticles.Remove(this);
        CleanupGhost();
    }

    private void Awake()
    {
        _particle = GetComponent<PlayerParticle>();
        _renderer = GetComponent<SpriteRenderer>();
        _camera = Camera.main;
        _noiseSeed = Random.Range(0f, 1000f);

        SetupPhysics();
    }

    private void Start()
    {
        if (_renderer.sprite != null)
        {
            _collider.radius = _renderer.sprite.bounds.extents.x;
        }

        if (!_isKinematicLocked)
        {
            _originalColor = _renderer.color;
        }
    }

    private void SetupPhysics()
    {
        _collider = gameObject.GetComponent<CircleCollider2D>() ?? gameObject.AddComponent<CircleCollider2D>();
        _collider.isTrigger = false;

        _sharedMaterial ??= new PhysicsMaterial2D("ParticleMaterial")
        {
            bounciness = Bounciness,
            friction = 0f
        };
        _collider.sharedMaterial = _sharedMaterial;

        _rb = gameObject.GetComponent<Rigidbody2D>() ?? gameObject.AddComponent<Rigidbody2D>();
        _rb.gravityScale = 0f;
        _rb.drag = 0f;
        _rb.angularDrag = 0f;
        _rb.useFullKinematicContacts = true;
        _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        _rb.constraints = RigidbodyConstraints2D.FreezeRotation;
    }

    public bool CustomUpdate()
    {
        if (UpdateCameraParallaxAndLifetime()) return false;

        if (!_isKinematicLocked && !_isRightDragging)
        {
            transform.Rotate(0f, 0f, Time.deltaTime * _particle.angularVelocity);
            UpdateFlocking();
        }

        return false;
    }

    private void Update()
    {
        CheckGlobalDoubleClick();

        if (_isRightClicking)
        {
            Vector3 currentMousePos = GetMouseWorldPos();

            if (!_isRightDragging && Vector3.Distance(currentMousePos, _rightClickStartPos) >= DuplicateDragThreshold)
            {
                _isRightDragging = true;
                SpawnGhost();
            }

            if (_isRightDragging && _ghostObject != null)
            {
                _ghostObject.transform.position = currentMousePos;
                UpdateGhostVisuals();
            }

            if (Input.GetMouseButtonUp(1))
            {
                EndRightClickDrag();
            }
            return;
        }

        if (_isKinematicLocked) return;

        UpdateAngularDecay();
        ApplyRandomTorque();
        ApplyCurvedTrajectory();
        EnsureMinimumSpeed();

        if (_isDragging)
        {
            Vector3 smoothedPos = Vector3.SmoothDamp(
                transform.position,
                _dragTargetPos,
                ref _dragVelocityRef,
                SmoothTime);

            Vector2 dragVelocity = (smoothedPos - transform.position) / Time.deltaTime;
            _rb.velocity = dragVelocity;
            _particle.velocity = dragVelocity;

            float scroll = Input.mouseScrollDelta.y;
            if (scroll != 0f)
            {
                bool isCtrlPressed = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
                bool isShiftPressed = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

                if (isCtrlPressed)
                {
                    Vector3 currentScale = transform.localScale;
                    float newScaleX = Mathf.Clamp(currentScale.x + scroll * ScaleSensitivity, MinScale, MaxScale);
                    float newScaleY = Mathf.Clamp(currentScale.y + scroll * ScaleSensitivity, MinScale, MaxScale);
                    transform.localScale = new Vector3(newScaleX, newScaleY, currentScale.z);
                }
                else
                {
                    float multiplier = isShiftPressed ? ShiftAngularMultiplier : 1.0f;
                    _particle.angularVelocity += scroll * AngularSensitivity * multiplier;
                }
            }
            return;
        }

        if (_isMovingToClickTarget)
        {
            Vector3 smoothedPos = Vector3.SmoothDamp(
                transform.position,
                _clickTargetPos,
                ref _clickMoveVelocityRef,
                SmoothTime);

            Vector2 moveVelocity = (smoothedPos - transform.position) / Time.deltaTime;
            _rb.velocity = moveVelocity;
            _particle.velocity = moveVelocity;

            if (Vector2.Distance(transform.position, _clickTargetPos) < 0.05f)
            {
                _isMovingToClickTarget = false;
                _rb.velocity = Vector2.zero;
                _particle.velocity = Vector2.zero;
            }
            return;
        }

        _rb.velocity = _particle.velocity;
    }

    private void StartRightClickPending()
    {
        _isRightClicking = true;
        _isRightDragging = false;
        _rightClickStartPos = GetMouseWorldPos();
    }

    private void SpawnGhost()
    {
        _ghostObject = Instantiate(gameObject, transform.parent);
        Destroy(_ghostObject.GetComponent<PlayerParticle>());
        Destroy(_ghostObject.GetComponent<DraggablePlayerParticle>());
        Destroy(_ghostObject.GetComponent<CircleCollider2D>());

        _ghostRenderer = _ghostObject.GetComponent<SpriteRenderer>();
        if (_ghostRenderer != null)
        {
            _ghostRenderer.sortingOrder += 1;
        }

        UpdateGhostVisuals();
    }

    private bool IsGhostOverlappingOriginal()
    {
        if (_ghostObject == null) return false;

        float dist = Vector2.Distance(_ghostObject.transform.position, transform.position);
        float originalRadius = _collider != null ? _collider.radius * transform.localScale.x : 0.5f;
        return dist < originalRadius * 2.0f;
    }

    private void UpdateGhostVisuals()
    {
        if (_ghostRenderer == null) return;

        if (IsGhostOverlappingOriginal())
        {
            _ghostRenderer.color = new Color(1f, 0.35f, 0.35f, 0.4f);
        }
        else
        {
            Color c = _originalColor;
            c.a = 0.5f;
            _ghostRenderer.color = c;
        }
    }

    private void EndRightClickDrag()
    {
        if (_isRightDragging && _ghostObject != null)
        {
            if (!IsGhostOverlappingOriginal())
            {
                GameObject newCopy = Instantiate(gameObject, _ghostObject.transform.position, transform.rotation, transform.parent);

                if (newCopy.TryGetComponent<DraggablePlayerParticle>(out var copyParticle))
                {
                    copyParticle._isRightClicking = false;
                    copyParticle._isRightDragging = false;
                    copyParticle._isDragging = false;
                    copyParticle._isKinematicLocked = false;
                    copyParticle._originalColor = _originalColor;

                    if (copyParticle._renderer != null)
                    {
                        copyParticle._renderer.color = _originalColor;
                    }

                    if (copyParticle._rb != null)
                    {
                        copyParticle._rb.bodyType = RigidbodyType2D.Dynamic;
                        copyParticle._rb.velocity = Vector2.zero;
                    }
                }
            }
        }
        else
        {
            ToggleKinematicLock();
        }

        CleanupGhost();
    }

    private void CleanupGhost()
    {
        if (_ghostObject != null)
        {
            Destroy(_ghostObject);
            _ghostObject = null;
            _ghostRenderer = null;
        }
        _isRightDragging = false;
        _isRightClicking = false;
    }

    private static void CheckGlobalDoubleClick()
    {
        if (Time.frameCount == _lastCheckedFrame) return;
        _lastCheckedFrame = Time.frameCount;

        if (Input.GetMouseButtonDown(0))
        {
            float timeSinceLastClick = Time.time - _lastClickTime;
            Vector3 mousePos = Input.mousePosition;
            float posSqrDist = (mousePos - _lastClickMousePos).sqrMagnitude;

            if (timeSinceLastClick <= DoubleClickTimeThreshold && posSqrDist <= DoubleClickPosThresholdSqr)
            {
                OnDoubleClick();
            }

            _lastClickTime = Time.time;
            _lastClickMousePos = mousePos;
        }
    }

    private static void OnDoubleClick()
    {
        if (ActiveParticles.Count == 0) return;

        Camera mainCam = Camera.main;
        if (mainCam == null) return;

        Vector3 targetWorldPos = mainCam.ScreenToWorldPoint(Input.mousePosition);
        targetWorldPos.z = 0f;

        DraggablePlayerParticle nearestParticle = null;
        float minSqrDistance = float.MaxValue;

        foreach (var particle in ActiveParticles)
        {
            if (particle == null || !particle.gameObject.activeInHierarchy || particle._isKinematicLocked) continue;

            Vector3 particlePos = particle.transform.position;
            particlePos.z = 0f;

            float sqrDist = (particlePos - targetWorldPos).sqrMagnitude;
            if (sqrDist < minSqrDistance)
            {
                minSqrDistance = sqrDist;
                nearestParticle = particle;
            }
        }

        nearestParticle?.StartMoveToTarget(targetWorldPos);
    }

    private void StartMoveToTarget(Vector3 worldPos)
    {
        _isDragging = false;
        _isMovingToClickTarget = true;
        _clickTargetPos = new Vector3(worldPos.x, worldPos.y, transform.position.z);
        _clickMoveVelocityRef = Vector3.zero;
    }

    private bool UpdateCameraParallaxAndLifetime()
    {
        Vector3 pos = transform.localPosition;
        float sqrDist = pos.sqrMagnitude;

        if (_particle.FollowCamera != null)
        {
            Vector3 camPos = _particle.FollowCamera.transform.position;
            camPos.z = 0f;

            if (LastCameraField.GetValue(_particle) is Vector3 lastCamera)
            {
                pos += (camPos - lastCamera) * (1f - transform.localScale.x);
                LastCameraField.SetValue(_particle, camPos);
            }

            sqrDist = ((Vector2)(pos - camPos)).sqrMagnitude;
        }

        if (sqrDist > _particle.maxDistance * _particle.maxDistance)
        {
            var pool = OwnerPoolField?.GetValue(_particle);
            pool?.GetType().GetMethod("Reclaim")?.Invoke(pool, new[] { _particle });
            return true;
        }

        transform.localPosition = pos;
        return false;
    }

    private void UpdateFlocking()
    {
        var menuInstance = MainMenuManagerPatch.Instance;
        if (menuInstance == null) return;

        Transform maskTr = menuInstance.screenMask.transform;
        Vector3 maskScale = maskTr.lossyScale;
        Vector2 center = maskTr.position;
        Vector2 curPos = transform.position;

        float xScale = maskScale.x * 0.5f + AdditionalScale;
        float yScale = maskScale.y * 0.5f + AdditionalScale;

        if (Mathf.Abs(curPos.x - center.x) <= xScale && Mathf.Abs(curPos.y - center.y) <= yScale)
        {
            _targetPos = Vector2.zero;
            return;
        }

        if (_targetPos == Vector2.zero)
        {
            _targetPos = center + Random.insideUnitCircle * RandomRange;
        }

        Vector2 separation = CalculateSeparation();
        Vector2 targetDir = (_targetPos - curPos).normalized;
        Vector2 desiredDir = (targetDir + separation * SeparationWeight).normalized;

        float speed = _particle.velocity.magnitude;
        if (speed <= 0f) return;

        Vector2 currentDir = _particle.velocity.normalized;
        float currentAngle = Mathf.Atan2(currentDir.y, currentDir.x) * Mathf.Rad2Deg;
        float targetAngle = Mathf.Atan2(desiredDir.y, desiredDir.x) * Mathf.Rad2Deg;
        float newAngle = Mathf.MoveTowardsAngle(currentAngle, targetAngle, TurnSpeed * Time.deltaTime);
        float rad = newAngle * Mathf.Deg2Rad;

        _particle.velocity = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * speed;
    }

    private Vector2 CalculateSeparation()
    {
        Vector2 separation = Vector2.zero;
        Transform parent = transform.parent;
        if (parent == null) return separation;

        Vector2 curPos = transform.position;

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child == transform || !child.TryGetComponent<PlayerParticle>(out _)) continue;

            Vector2 diff = curPos - (Vector2)child.position;
            float sqrDist = diff.sqrMagnitude;

            if (sqrDist <= 0.001f)
            {
                separation += Random.insideUnitCircle.normalized;
            }
            else if (sqrDist < SeparationDistanceSqr)
            {
                float dist = Mathf.Sqrt(sqrDist);
                separation += diff.normalized * (1f - dist / 1.5f);
            }
        }
        return separation;
    }

    private void UpdateAngularDecay()
    {
        float currentSpeed = _particle.angularVelocity;
        float absSpeed = Mathf.Abs(currentSpeed);

        if (absSpeed <= MinAngularVelocity) return;

        float decayRate = absSpeed > MaxAngularVelocity ? FastDecayRate : NormalDecayRate;
        float targetSpeed = MinAngularVelocity * Mathf.Sign(currentSpeed);
        _particle.angularVelocity = Mathf.MoveTowards(currentSpeed, targetSpeed, decayRate * Time.deltaTime);
    }

    private void ApplyRandomTorque()
    {
        if (_isDragging || _isRightClicking) return;

        float randomTorque = Random.Range(-RandomTorqueForce, RandomTorqueForce);
        _particle.angularVelocity += randomTorque * Time.deltaTime;
    }

    private void ApplyCurvedTrajectory()
    {
        if (_isDragging || _isMovingToClickTarget || _isRightClicking) return;

        Vector2 vel = _particle.velocity;
        float speed = vel.magnitude;
        if (speed <= 0.01f) return;

        float noiseValue = (Mathf.PerlinNoise(Time.time * NoiseFrequency, _noiseSeed) - 0.5f) * 2f;
        float turnAngle = noiseValue * NoiseStrength * Time.deltaTime;

        float currentAngle = Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg;
        float rad = (currentAngle + turnAngle) * Mathf.Deg2Rad;

        _particle.velocity = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * speed;
    }

    private void EnsureMinimumSpeed()
    {
        if (_isDragging || _isMovingToClickTarget || _isRightClicking) return;

        Vector2 velocity = _particle.velocity;
        float speed = velocity.magnitude;

        if (speed < MinMoveSpeed)
        {
            float newSpeed = Mathf.MoveTowards(speed, MinMoveSpeed, SpeedRecovery * Time.deltaTime);
            _particle.velocity = speed > 0.01f ? velocity.normalized * newSpeed : Random.insideUnitCircle.normalized * newSpeed;
        }
    }

    private void ToggleKinematicLock()
    {
        _isKinematicLocked = !_isKinematicLocked;

        if (_isKinematicLocked)
        {
            _rb.bodyType = RigidbodyType2D.Kinematic;
            _rb.velocity = Vector2.zero;
            _particle.velocity = Vector2.zero;
            _particle.angularVelocity = 0f;
            _isMovingToClickTarget = false;
            _isDragging = false;

            _renderer.color = _originalColor * 0.85f;
        }
        else
        {
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _renderer.color = _originalColor;
        }
    }

    private Vector3 GetMouseWorldPos()
    {
        _camera ??= Camera.main;
        var pos = _camera.ScreenToWorldPoint(Input.mousePosition);
        pos.z = transform.position.z;
        return pos;
    }

    private void OnMouseEnter()
    {
        if (_isDragging || _isKinematicLocked || _isRightClicking) return;
        _renderer.color = _originalColor * 1.2f;
    }

    private void OnMouseExit()
    {
        if (!_isDragging && !_isKinematicLocked && !_isRightClicking) _renderer.color = _originalColor;
    }

    private void OnMouseOver()
    {
        if (Input.GetMouseButtonDown(1) && !_isRightClicking)
        {
            StartRightClickPending();
        }
    }

    private void OnMouseDown()
    {
        if (_isKinematicLocked)
        {
            ToggleKinematicLock();
        }

        _isDragging = true;
        _isMovingToClickTarget = false;
        _dragTargetPos = GetMouseWorldPos();
        _dragVelocityRef = Vector3.zero;
        _particle.velocity = Vector2.zero;

        _rb.bodyType = RigidbodyType2D.Dynamic;
    }

    private void OnMouseDrag() => _dragTargetPos = GetMouseWorldPos();

    private void OnMouseUp()
    {
        if (!_isDragging) return;

        _isDragging = false;
        _renderer.color = _originalColor;

        Vector2 throwVel = (Vector2)_dragVelocityRef * ThrowMultiplier;
        Vector2 clampedVel = Vector2.ClampMagnitude(throwVel, MaxThrowSpeed);

        _particle.velocity = clampedVel;
        _rb.velocity = clampedVel;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (_isDragging || _isKinematicLocked || _rb == null || _isRightClicking) return;

        float absAngularVel = Mathf.Abs(_particle.angularVelocity);
        bool isHighSpin = absAngularVel > HighSpinThreshold;

        float currentDamping = isHighSpin ? HighSpinCollisionDamping : CollisionDamping;
        Vector2 resultVelocity = _rb.velocity * currentDamping;

        if (collision.contactCount > 0)
        {
            Vector2 normal = collision.contacts[0].normal;
            Vector2 tangent = new Vector2(-normal.y, normal.x);

            float myScale = transform.localScale.x;
            float otherScale = collision.collider.transform.localScale.x;

            float rawScaleRatio = otherScale / Mathf.Max(myScale, 0.001f);
            float scaleRatio = Mathf.Clamp(
                Mathf.Lerp(1.0f, rawScaleRatio, ScaleBounceSensitivity),
                MinScaleRatio,
                MaxScaleRatio
            );

            float spinPush = _particle.angularVelocity * SpinPushInfluence;
            if (collision.collider.TryGetComponent<PlayerParticle>(out var other))
            {
                spinPush += other.angularVelocity * SpinPushInfluence * 0.5f;
            }

            spinPush = Mathf.Clamp(spinPush, -MaxSpinPushBonus, MaxSpinPushBonus);
            resultVelocity += tangent * (spinPush * scaleRatio);

            if (isHighSpin)
            {
                resultVelocity *= HighSpinBounceMultiplier * scaleRatio;
            }
            else
            {
                float baseImpact = _rb.velocity.magnitude * Bounciness;
                resultVelocity += normal * (baseImpact * (scaleRatio - 1.0f));
            }
        }

        if (isHighSpin)
        {
            _particle.angularVelocity *= HighSpinAngularDecayMultiplier;
        }

        _rb.velocity = resultVelocity;
        _particle.velocity = resultVelocity;
    }
}