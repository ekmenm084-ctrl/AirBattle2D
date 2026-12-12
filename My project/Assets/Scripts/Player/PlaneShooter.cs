using UnityEngine;

/// <summary>
/// Uçağın silah sistemi. Mermi üretir ve ateş hızını yönetir.
/// P1: Space (Boşluk) veya Ateş Butonu
/// P2 (Online/2P): Enter, Keypad 0 veya Aşağı Ok (▼)
/// </summary>
public class PlaneShooter : MonoBehaviour
{
    [Header("Silah Ayarları")]
    public GameObject bulletPrefab;         // Bullet prefab'ı
    public Transform firePoint;             // Merminin çıktığı nokta
    public float fireRate = 0.28f;          // Seri ateş hızı
    public float bulletDamage = 20f;        // Mermi hasarı
    public float criticalChance = 0f;       // % Kritik Vuruş Şansı (2x Hasar)
    public HangarManager.AircraftType aircraftType = HangarManager.AircraftType.F16Viper;
    public bool isEnemy = false;

    [Header("Çoklu / Boss Atış Sistemi")]
    public int bulletsPerShot = 1;          // 1: Tekli, 2: Çiftli, 3: Üçlü
    public float bulletSpread = 0.35f;      // Namlular arası yatay mesafe

    [Header("Mermi Sesi ve Namlu Parlama Animasyonu")]
    public Sprite muzzleFlashSprite;
    public bool enableRecoil = true;

    private float _nextFireTime = 0f;
    private bool _fireRequested = false;
    private Coroutine _recoilCoroutine;
    private Coroutine _overdriveCoroutine;
    private float _overdriveTimer = 0f;
    public bool isOverdriveActive { get; private set; } = false;

    private bool _ultiBoostActive = false;
    private int _ultiMinBarrels = 1;
    private float _ultiMaxFireRate = 1f;
    private float _ultiDamageMultiplier = 1f;

    public void RequestFire() => _fireRequested = true;
    public void FireManual() => TryFire();

    public void SetUltimateBoost(bool active, int minBarrels = 1, float maxFireRate = 1f, float damageMultiplier = 1f)
    {
        _ultiBoostActive = active;
        _ultiMinBarrels = active ? minBarrels : 1;
        _ultiMaxFireRate = active ? maxFireRate : 1f;
        _ultiDamageMultiplier = active ? damageMultiplier : 1f;
    }

    private float GetEffectiveFireRate()
    {
        float rate = fireRate;
        if (isOverdriveActive) rate = Mathf.Min(rate, 0.12f);
        if (_ultiBoostActive) rate = Mathf.Min(rate, _ultiMaxFireRate);
        return Mathf.Max(0.03f, rate);
    }

    private int GetEffectiveBulletsPerShot()
    {
        int count = bulletsPerShot;
        if (isOverdriveActive) count = Mathf.Max(3, count + 1);
        if (_ultiBoostActive) count = Mathf.Max(count, _ultiMinBarrels);
        return count;
    }

    private float GetEffectiveBulletDamage()
    {
        return bulletDamage * (_ultiBoostActive ? _ultiDamageMultiplier : 1f);
    }

    private float GetEffectiveCritChance()
    {
        float crit = criticalChance;
        if (isOverdriveActive) crit = Mathf.Min(0.85f, crit + 0.25f);
        return crit;
    }

    private void OnDisable()
    {
        isOverdriveActive = false;
        _overdriveTimer = 0f;
        _overdriveCoroutine = null;
        _ultiBoostActive = false;
        _ultiDamageMultiplier = 1f;
    }

    private void Start()
    {
        PlaneController pc = GetComponent<PlaneController>();
        if (pc != null && pc.isPlayer1)
        {
            if (criticalChance <= 0f)
            {
                var stats = HangarManager.GetAircraftBaseStats(aircraftType);
                criticalChance = Mathf.Clamp01(stats.critChancePercent / 100f);
            }
        }
    }

    /// <summary>
    /// Ganimet kutusundan alınan aşırı yükleme ile uçağı geçici olarak süper seri 3'lü atış moduna geçirir.
    /// Üst üste alınsa veya Ulti/Yükseltme ile çakışsa bile kalıcı silah değerlerini bozmaz.
    /// </summary>
    public void ActivateOverdrive(float duration)
    {
        _overdriveTimer = Mathf.Max(_overdriveTimer, duration);
        if (_overdriveCoroutine == null)
            _overdriveCoroutine = StartCoroutine(OverdriveRoutine());
    }

    private System.Collections.IEnumerator OverdriveRoutine()
    {
        isOverdriveActive = true;
        while (_overdriveTimer > 0f)
        {
            _overdriveTimer -= Time.deltaTime;
            yield return null;
        }
        _overdriveTimer = 0f;
        isOverdriveActive = false;
        _overdriveCoroutine = null;
    }

    private void Update()
    {
        if (Time.timeScale <= 0.01f) return;
        if (GameManager.Instance != null && GameManager.Instance.IsGameEnded) return;

        PlaneController pc = GetComponent<PlaneController>();
        if (pc == null) return;

        bool isTwoPlayer = (GameSettings.SelectedMode == GameSettings.GameMode.Online) ||
                           (GameManager.Instance != null && GameManager.Instance.CurrentMode == GameManager.GameMode.TwoPlayer);

        if (pc.isPlayer1)
        {
            // P1 Ateş Tuşları: Space (Boşluk) veya F
            try
            {
                if (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.F))
                {
                    _fireRequested = true;
                }
            }
            catch { }
        }
        else if (isTwoPlayer)
        {
            // P2 Ateş Tuşları: Space (diğeri gibi!), Enter, KeypadEnter, Keypad 0, Yukarı Ok, Aşağı Ok, Sağ Ctrl, Sağ Shift, K
            try
            {
                if (Input.GetKey(KeyCode.Space) ||
                    Input.GetKey(KeyCode.Return) ||
                    Input.GetKey(KeyCode.KeypadEnter) ||
                    Input.GetKey(KeyCode.Keypad0) ||
                    Input.GetKey(KeyCode.DownArrow) ||
                    Input.GetKey(KeyCode.UpArrow) ||
                    Input.GetKey(KeyCode.RightControl) ||
                    Input.GetKey(KeyCode.RightShift) ||
                    Input.GetKey(KeyCode.K))
                {
                    _fireRequested = true;
                }
            }
            catch { }
        }

        if (_fireRequested)
        {
            TryFire();
            _fireRequested = false;
        }
    }

    /// <summary>Mermi fırlatır (Tekli, Çiftli veya Üçlü Boss salvosu) ve mermi sesi/namlu parlaması oluşturur.</summary>
    public void TryFire()
    {
        if (Time.time < _nextFireTime) return;
        if (bulletPrefab == null) return;

        int effectiveBullets = GetEffectiveBulletsPerShot();
        _nextFireTime = Time.time + GetEffectiveFireRate();

        Vector3 basePos = firePoint != null ? firePoint.position : transform.position + transform.up * 0.65f;
        Quaternion spawnRot = firePoint != null ? firePoint.rotation : transform.rotation;

        if (effectiveBullets <= 1)
        {
            SpawnSingleBullet(basePos, spawnRot);
            TriggerMuzzleFlash(basePos, spawnRot);
        }
        else if (effectiveBullets == 2)
        {
            // Çift namlulu paralel atış (Boss 1 / Boss 2)
            Vector3 leftPos = basePos - transform.right * (bulletSpread * 0.5f);
            Vector3 rightPos = basePos + transform.right * (bulletSpread * 0.5f);
            SpawnSingleBullet(leftPos, spawnRot);
            SpawnSingleBullet(rightPos, spawnRot);
            TriggerMuzzleFlash(leftPos, spawnRot);
            TriggerMuzzleFlash(rightPos, spawnRot);
        }
        else
        {
            // Üçlü salvo atışı (Boss 3 / Final Boss)
            Vector3 leftPos = basePos - transform.right * bulletSpread;
            Vector3 rightPos = basePos + transform.right * bulletSpread;
            SpawnSingleBullet(leftPos, spawnRot);
            SpawnSingleBullet(basePos, spawnRot);
            SpawnSingleBullet(rightPos, spawnRot);
            TriggerMuzzleFlash(leftPos, spawnRot);
            TriggerMuzzleFlash(basePos, spawnRot);
            TriggerMuzzleFlash(rightPos, spawnRot);
        }

        // Her uçağa özel dinamik makineli top / plazma ateş sesi
        if (!isEnemy)
        {
            AudioManager.EnsureInstance()?.PlayGunfireForAircraft(aircraftType, effectiveBullets > 1);
        }
        else
        {
            AudioManager.EnsureInstance()?.PlayGunfire(effectiveBullets > 1);
        }

        // Namlu ateşleme görsel geri bildirimi (Sprite ölçek tepmesi)
        if (enableRecoil)
        {
            TriggerRecoil();
        }
    }

    private GameObject _muzzleFlashObj;
    private SpriteRenderer _muzzleFlashRenderer;
    private Coroutine _flashCoroutine;

    private void EnsureMuzzleFlashObject()
    {
        if (_muzzleFlashObj != null) return;

        if (muzzleFlashSprite == null)
        {
            muzzleFlashSprite = Resources.Load<Sprite>("muzzle_flash");
        }

        _muzzleFlashObj = new GameObject("MuzzleFlashFX");
        _muzzleFlashObj.transform.SetParent(transform, false);

        Vector3 localOffset = firePoint != null ? transform.InverseTransformPoint(firePoint.position) : new Vector3(0f, 0.65f, 0f);
        _muzzleFlashObj.transform.localPosition = localOffset;
        _muzzleFlashObj.transform.localRotation = Quaternion.identity;

        _muzzleFlashRenderer = _muzzleFlashObj.AddComponent<SpriteRenderer>();
        if (muzzleFlashSprite != null) _muzzleFlashRenderer.sprite = muzzleFlashSprite;
        _muzzleFlashRenderer.sortingOrder = 14;
        _muzzleFlashObj.SetActive(false);
    }

    private void TriggerMuzzleFlash(Vector3 position, Quaternion rotation)
    {
        EnsureMuzzleFlashObject();

        if (_flashCoroutine != null)
            StopCoroutine(_flashCoroutine);

        _flashCoroutine = StartCoroutine(AnimateMuzzleFlashRoutine());
    }

    private System.Collections.IEnumerator AnimateMuzzleFlashRoutine()
    {
        if (_muzzleFlashObj != null)
        {
            _muzzleFlashObj.SetActive(true);
            if (_muzzleFlashRenderer != null)
            {
                if (isEnemy)
                {
                    _muzzleFlashRenderer.color = new Color(1.0f, 0.35f, 0.20f);
                    _muzzleFlashObj.transform.localScale = Vector3.one * 1.15f;
                }
                else
                {
                    switch (aircraftType)
                    {
                        case HangarManager.AircraftType.A10TankBuster:
                            _muzzleFlashRenderer.color = new Color(1.0f, 0.45f, 0.12f);
                            _muzzleFlashObj.transform.localScale = Vector3.one * 1.60f;
                            break;
                        case HangarManager.AircraftType.F22Raptor:
                            _muzzleFlashRenderer.color = new Color(0.35f, 0.95f, 1.0f);
                            _muzzleFlashObj.transform.localScale = Vector3.one * 0.95f;
                            break;
                        case HangarManager.AircraftType.Su57Felon:
                            _muzzleFlashRenderer.color = new Color(1.0f, 0.20f, 0.60f);
                            _muzzleFlashObj.transform.localScale = Vector3.one * 1.35f;
                            break;
                        case HangarManager.AircraftType.F35Lightning:
                            _muzzleFlashRenderer.color = new Color(0.30f, 1.0f, 0.60f);
                            _muzzleFlashObj.transform.localScale = Vector3.one * 1.15f;
                            break;
                        case HangarManager.AircraftType.KaanApex:
                            _muzzleFlashRenderer.color = new Color(0.10f, 0.95f, 1.0f);
                            _muzzleFlashObj.transform.localScale = Vector3.one * 1.45f;
                            break;
                        default:
                            _muzzleFlashRenderer.color = new Color(1.0f, 0.85f, 0.30f);
                            _muzzleFlashObj.transform.localScale = Vector3.one * 1.05f;
                            break;
                    }
                }
            }
            yield return new WaitForSeconds(0.045f);
            if (_muzzleFlashObj != null)
            {
                _muzzleFlashObj.SetActive(false);
            }
        }
        _flashCoroutine = null;
    }

    private void TriggerRecoil()
    {
        if (_recoilCoroutine != null)
            StopCoroutine(_recoilCoroutine);

        _recoilCoroutine = StartCoroutine(RecoilRoutine());
    }

    private System.Collections.IEnumerator RecoilRoutine()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            Vector3 originalScale = sr.transform.localScale;
            sr.transform.localScale = new Vector3(originalScale.x * 1.05f, originalScale.y * 0.93f, originalScale.z);
            yield return new WaitForSeconds(0.045f);
            if (sr != null)
            {
                sr.transform.localScale = originalScale;
            }
        }
        _recoilCoroutine = null;
    }

    private void SpawnSingleBullet(Vector3 position, Quaternion rotation)
    {
        GameObject bullet = Instantiate(bulletPrefab, position, rotation);
        Bullet b = bullet.GetComponent<Bullet>();
        if (b != null)
        {
            bool isCrit = (Random.value < GetEffectiveCritChance());
            b.isCritical = isCrit;
            b.damage = GetEffectiveBulletDamage() * (isCrit ? 2.0f : 1.0f);
            b.owner = gameObject;

            if (isEnemy)
            {
                b.ApplyEnemyStyle(GetEffectiveBulletsPerShot() > 2, false, null);
            }
            else
            {
                b.ApplyAircraftStyle(aircraftType);
            }
        }

        // Merminin ateş eden uçağın collider'ına çarpıp uçağı takmasını/durdurmasını kesinlikle engelle
        Collider2D planeCol = GetComponent<Collider2D>();
        Collider2D bulletCol = bullet.GetComponent<Collider2D>();
        if (planeCol != null && bulletCol != null)
        {
            Physics2D.IgnoreCollision(planeCol, bulletCol);
        }
    }

    /// <summary>
    /// Mermi Cehennemi (Bullet Hell) veya özel mermi desenleri için istenen yöne, hıza ve renge sahip mermi fırlatır.
    /// </summary>
    public GameObject SpawnCustomBullet(Vector3 position, Vector2 direction, float speed = 10f, float damage = 15f, Color? bulletColor = null)
    {
        if (bulletPrefab == null) return null;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        Quaternion rot = Quaternion.Euler(0f, 0f, angle);

        GameObject bullet = Instantiate(bulletPrefab, position, rot);
        Bullet b = bullet.GetComponent<Bullet>();
        if (b != null)
        {
            b.speed = speed;
            b.damage = damage;
            b.owner = gameObject;

            if (bulletColor.HasValue)
            {
                b.ApplyCustomStyle(bulletColor.Value, speed);
            }
            else if (isEnemy)
            {
                b.ApplyEnemyStyle(false, false, null);
            }
            else
            {
                b.ApplyAircraftStyle(aircraftType);
            }
        }

        Collider2D planeCol = GetComponent<Collider2D>();
        Collider2D bulletCol = bullet.GetComponent<Collider2D>();
        if (planeCol != null && bulletCol != null)
        {
            Physics2D.IgnoreCollision(planeCol, bulletCol);
        }

        return bullet;
    }
}
