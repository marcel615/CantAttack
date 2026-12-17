using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerParryActionHandler : MonoBehaviour
{
    PlayerController playerController;

    // 조준 중에는 패링 성공 시점의 장비를 유지한다.
    Coroutine aiming;
    GameObject reflected;
    float aimScale;
    float previousScale;

    //Proximity 패리모드 관련
    const float ProximityMaxRadius = 10f;
    readonly List<Collider2D> proximityHits = new List<Collider2D>(16);
    ContactFilter2D proximityFilter;

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
        proximityFilter.SetLayerMask(LayerMask.GetMask("Enemy", "Trap"));
    }
    private void OnEnable()
    {
        //현재 선택된 방패가 업데이트 되었을 때
        PlayerEvents.OnCurrentShieldUpdated += CurrentShieldUpdated;

        //현재 선택된 패리모드가 업데이트 되었을 때
        PlayerEvents.OnCurrentParryModeUpdated += CurrentParryModeUpdated;

        //PlayerParry가 성공했을 때
        PlayerEvents.OnPlayerParrySuccess += ParrySuccess;
        PlayerEvents.OnPlayerDead += CancelAim;

        //PlayerParry가 투사체 패링에 성공했을 때
        PlayerEvents.OnProjectileParried += ProjectileParried;

    }
    private void OnDisable()
    {
        //현재 선택된 방패가 업데이트 되었을 때
        PlayerEvents.OnCurrentShieldUpdated -= CurrentShieldUpdated;

        //현재 선택된 패리모드가 업데이트 되었을 때
        PlayerEvents.OnCurrentParryModeUpdated -= CurrentParryModeUpdated;

        //PlayerParry가 성공했을 때
        PlayerEvents.OnPlayerParrySuccess -= ParrySuccess;
        PlayerEvents.OnPlayerDead -= CancelAim;

        //PlayerParry가 투사체 패링에 성공했을 때
        PlayerEvents.OnProjectileParried -= ProjectileParried;
        CancelAim();
    }
    //현재 선택된 방패가 업데이트 되었을 때
    void CurrentShieldUpdated(ShieldDataSO curShield, int curIndex)
    {
        playerController.currentShield = curShield;
    }
    //현재 선택된 패리모드가 업데이트 되었을 때
    void CurrentParryModeUpdated(ParryModeDataSO curParryMode, int curIndex)
    {
        playerController.currentParryMode = curParryMode;
    }

    //PlayerParry가 성공했을 때
    void ParrySuccess()
    {
        //패리 성공 보상
        //일시적 무적
        playerController.InvincibleTimer = playerController.parrySuccessInvincibleTime;
        playerController.isInvincible = true;
        //공중에서 기술 사용횟수 초기화
        playerController.isParriedInAir = false;
        playerController.isDashedInAir = false;
        playerController.jumpCount = 1;
    }

    //PlayerParry가 투사체 패링에 성공했을 때
    void ProjectileParried(ProjectileBase prefab, GameObject sender)
    {
        var shield = playerController.currentShield;
        var mode = playerController.currentParryMode;
        if (!shield || !mode || shield.shieldType == ShieldType.Empty ||
            mode.parryModeType == ParryModeType.Empty || mode.parryModeType == ParryModeType.Absorb)
            return;

        CancelAim();
        Vector2 position = prefab.transform.position;
        if (shield.shieldType == ShieldType.Reflect)
        {
            reflected = Instantiate(prefab.gameObject, position, Quaternion.identity);
            reflected.SetActive(false);
        }

        GameObject target = null;
        switch (mode.parryModeType)
        {
            case ParryModeType.Counter:
                target = sender;
                break;
            case ParryModeType.Proximity:
                target = FindProximityObject(ProximityMaxRadius);
                break;
            case ParryModeType.Directional:
                aiming = StartCoroutine(Aim(shield, mode, position));
                return;
        }

        Fire(shield, position, target, target ? Vector2.zero : Facing);
    }

    Vector2 Facing => new Vector2(playerController.isHeadToRight, 0);

    //패리모드가 Proximity일 때 범위 내 가장 가까운 적 찾는 메서드
    GameObject FindProximityObject(float radius)
    {
        Vector3 origin = transform.position;
        proximityFilter.useTriggers = Physics2D.queriesHitTriggers;
        Physics2D.OverlapCircle(origin, radius, proximityFilter, proximityHits);

        GameObject nearest = null;
        float minDistance = float.PositiveInfinity;
        foreach (Collider2D candidate in proximityHits)
        {
            float distance = (candidate.transform.position - origin).sqrMagnitude;
            if (distance < minDistance)
            {
                nearest = candidate.gameObject;
                minDistance = distance;
            }
        }

        proximityHits.Clear();
        return nearest;
    }
    public void CancelAim()
    {
        if (aiming != null)
        {
            StopCoroutine(aiming);
            EndAim();
        }
        if (reflected) Destroy(reflected);
        reflected = null;
    }

    void EndAim()
    {
        aiming = null;
        // 메뉴 정지나 사망 연출이 적용한 시간 배율을 덮어쓰지 않는다.
        if (Mathf.Approximately(Time.timeScale, aimScale)) Time.timeScale = previousScale;
    }

    IEnumerator Aim(ShieldDataSO shield, ParryModeDataSO mode, Vector2 position)
    {
        previousScale = Time.timeScale;
        aimScale = mode.directional.slowModeScale;
        Time.timeScale = aimScale;

        // 직전에 누른 이동 키를 무시하고, 첫 방향 입력 후 짧게 수정할 수 있다.
        float elapsed = -0.5f;
        float deadline = mode.directional.maxWaitTime;
        Vector2 direction = Vector2.zero;
        while (elapsed < deadline)
        {
            yield return null;
            if (Time.timeScale == 0f && aimScale > 0f) continue;
            if (Time.timeScale == 1f) Time.timeScale = aimScale;
            elapsed += Time.unscaledDeltaTime;
            if (elapsed < 0f) continue;

            Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (input.sqrMagnitude <= 0.01f) continue;
            if (direction == Vector2.zero)
                deadline = Mathf.Min(deadline, elapsed + mode.directional.confirmDelay);
            direction = input.normalized;
        }

        EndAim();
        Fire(shield, position, null, direction == Vector2.zero ? Facing : direction);
    }

    void Fire(ShieldDataSO shield, Vector2 position, GameObject target, Vector2 direction)
    {
        ProjectileBase shot;
        switch (shield.shieldType)
        {
            case ShieldType.Impact:
                // 실제 반동은 PlayerParryState가 한 번만 적용한다.
                if (target) PlayerEvents.InvokeParryActionTargetSet(target);
                else PlayerEvents.InvokeParryActionDirectionSet(direction);
                return;
            case ShieldType.Scatter:
                Scatter(shield, position, target, direction);
                return;
            case ShieldType.Reflect:
                if (!reflected) return;
                reflected.layer = LayerMask.NameToLayer("PlayerAttack");
                reflected.GetComponent<Collider2D>().enabled = true;
                shot = reflected.GetComponent<ProjectileBase>();
                reflected.SetActive(true);
                reflected = null;
                break;
            case ShieldType.Flame:
                shot = Instantiate(shield.parryProjectilePrefab, position, Quaternion.identity)
                    .GetComponent<ProjectileBase>();
                break;
            default:
                return;
        }

        if (target)
        {
            shot.SetTarget(target, gameObject);
            PlayerEvents.InvokeParryActionTargetSet(target);
        }
        else
        {
            shot.SetDirection(direction, gameObject);
            PlayerEvents.InvokeParryActionDirectionSet(direction);
        }
    }

    void Scatter(ShieldDataSO shield, Vector2 position, GameObject target, Vector2 direction)
    {
        //현재 방패에서 값 가져오기
        int pelletCount = shield.scatter.pelletCount;
        float spreadDeg = shield.scatter.spreadDeg;
        float jitterDeg = shield.scatter.jitterDeg;
        float speedVariance = shield.scatter.speedVariance;

        // 기본 방향 설정
        Vector2 baseDir = (direction == Vector2.zero)
            ? (target.transform.position - transform.position).normalized
            : direction.normalized;

        //전체 퍼짐 각도(spreadDeg)의 절반 구하기
        float half = spreadDeg * 0.5f;
        //펠릿마다의 간격 구하기
        float step = pelletCount > 1 ? spreadDeg / (pelletCount - 1) : 0f;

        //펠릿 개수만큼 반복 생성하기
        for (int i = 0; i < pelletCount; i++)
        {
            float angle = -half + (step * i) + Random.Range(-jitterDeg, jitterDeg);
            Quaternion rot = Quaternion.AngleAxis(angle, Vector3.forward);
            Vector2 shotDir = rot * baseDir;

            // 개별 탄환 생성
            var pellet = Instantiate(shield.parryProjectilePrefab, position, rot);
            var proj = pellet.GetComponent<ProjectileBase>();

            // 속도 랜덤 적용
            proj.speed *= Random.Range(1f - speedVariance, 1f + speedVariance);

            // 발사 처리 (각 pellet마다)
            proj.SetDirection(shotDir, gameObject);
            PlayerEvents.InvokeParryActionDirectionSet(shotDir);
        }
    }
}
