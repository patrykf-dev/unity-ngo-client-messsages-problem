using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public enum MoveMode
{
    Always,
    OnlyWhileClientJoins,
    OnlyAfterClientJoined,
}

public class Mover : NetworkBehaviour
{
    public static readonly List<Mover> All = new List<Mover>();

    public MoveMode Mode = MoveMode.Always;
    public float Speed = 3f;
    public float HalfRange = 40f;
    public float MoveSecondsAfterJoinStart = 1.5f;

    private bool m_IsMoving;
    private float m_StopMovingTime = -1f;
    private float m_Direction = 1f;

    public override void OnNetworkSpawn()
    {
        All.Add(this);
        if (IsServer)
        {
            m_IsMoving = Mode == MoveMode.Always;
        }
    }

    public override void OnNetworkDespawn()
    {
        All.Remove(this);
    }

    public void OnClientSynchronizationStarted()
    {
        if (Mode == MoveMode.OnlyWhileClientJoins)
        {
            m_IsMoving = true;
            m_StopMovingTime = Time.time + MoveSecondsAfterJoinStart;
        }
    }

    public void OnClientSynchronized()
    {
        if (Mode == MoveMode.OnlyAfterClientJoined)
        {
            m_IsMoving = true;
        }
    }

    public void TeleportInPlace()
    {
        GetComponent<NetworkTransform>().Teleport(transform.position, transform.rotation, transform.localScale);
    }

    private void Update()
    {
        if (!IsServer || !IsSpawned)
        {
            return;
        }

        if (m_StopMovingTime > 0f && Time.time >= m_StopMovingTime)
        {
            m_IsMoving = false;
            m_StopMovingTime = -1f;
        }

        if (!m_IsMoving)
        {
            return;
        }

        var position = transform.position;
        position.z += m_Direction * Speed * Time.deltaTime;
        if (Mathf.Abs(position.z) > HalfRange)
        {
            position.z = Mathf.Sign(position.z) * HalfRange;
            m_Direction = -m_Direction;
        }
        transform.position = position;
    }
}
