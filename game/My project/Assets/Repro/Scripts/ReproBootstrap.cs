using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(NetworkManager))]
public class ReproBootstrap : MonoBehaviour
{
    public string GameSceneName = "Game";
    public string LoadingDelaySceneName = "LoadingDelay";
    public float ClientLoadDelaySeconds = 4f;
    public NetworkObject[] MoverPrefabs;
    public float MoverSpacingX = 4f;

    private NetworkManager m_NetworkManager;
    private AsyncOperation m_LoadingDelayOperation;
    private float m_ReleaseLoadingDelayTime = -1f;
    private float m_SyncStartTime = -1f;
    private float m_SyncDuration = -1f;

    private void Awake()
    {
        m_NetworkManager = GetComponent<NetworkManager>();
        Application.runInBackground = true;
        Application.targetFrameRate = 60;
    }

    public void StartHost()
    {
        if (!m_NetworkManager.StartHost())
        {
            return;
        }

        m_NetworkManager.SceneManager.OnSceneEvent += OnSceneEvent;
        m_NetworkManager.SceneManager.LoadScene(GameSceneName, LoadSceneMode.Single);
    }

    public void StartClient()
    {
        if (ClientLoadDelaySeconds > 0f)
        {
            m_LoadingDelayOperation = SceneManager.LoadSceneAsync(LoadingDelaySceneName, LoadSceneMode.Additive);
            m_LoadingDelayOperation.allowSceneActivation = false;
        }

        if (!m_NetworkManager.StartClient())
        {
            return;
        }

        m_NetworkManager.SceneManager.OnSceneEvent += OnSceneEvent;
    }

    public void TeleportAllMovers()
    {
        foreach (var mover in Mover.All)
        {
            mover.TeleportInPlace();
        }
    }

    private void OnSceneEvent(SceneEvent sceneEvent)
    {
        if (m_NetworkManager.IsServer)
        {
            OnServerSceneEvent(sceneEvent);
        }
        else
        {
            OnClientSceneEvent(sceneEvent);
        }
    }

    private void OnServerSceneEvent(SceneEvent sceneEvent)
    {
        var isRemoteClient = sceneEvent.ClientId != NetworkManager.ServerClientId;
        switch (sceneEvent.SceneEventType)
        {
            case SceneEventType.LoadEventCompleted when sceneEvent.SceneName == GameSceneName:
                SpawnMovers();
                break;
            case SceneEventType.Synchronize when isRemoteClient:
                foreach (var mover in Mover.All)
                {
                    mover.OnClientSynchronizationStarted();
                }
                break;
            case SceneEventType.SynchronizeComplete when isRemoteClient:
                foreach (var mover in Mover.All)
                {
                    mover.OnClientSynchronized();
                }
                break;
        }
    }

    private void OnClientSceneEvent(SceneEvent sceneEvent)
    {
        if (sceneEvent.ClientId != m_NetworkManager.LocalClientId)
        {
            return;
        }

        switch (sceneEvent.SceneEventType)
        {
            case SceneEventType.Synchronize:
                m_SyncStartTime = Time.realtimeSinceStartup;
                if (m_LoadingDelayOperation != null)
                {
                    m_ReleaseLoadingDelayTime = Time.realtimeSinceStartup + ClientLoadDelaySeconds;
                }
                break;
            case SceneEventType.SynchronizeComplete:
                m_SyncDuration = Time.realtimeSinceStartup - m_SyncStartTime;
                break;
        }
    }

    private void SpawnMovers()
    {
        for (var i = 0; i < MoverPrefabs.Length; i++)
        {
            var x = (i - (MoverPrefabs.Length - 1) * 0.5f) * MoverSpacingX;
            var instance = Instantiate(MoverPrefabs[i], new Vector3(x, 0f, 0f), Quaternion.identity);
            instance.Spawn();
        }
    }

    private void Update()
    {
        if (m_ReleaseLoadingDelayTime > 0f && Time.realtimeSinceStartup >= m_ReleaseLoadingDelayTime)
        {
            m_ReleaseLoadingDelayTime = -1f;
            m_LoadingDelayOperation.allowSceneActivation = true;
        }
    }

    private void OnGUI()
    {
        GUILayout.BeginArea(new Rect(10, 10, 320, 200));
        if (!m_NetworkManager.IsListening)
        {
            if (GUILayout.Button("Start Host"))
            {
                StartHost();
            }
            if (GUILayout.Button("Start Client"))
            {
                StartClient();
            }
        }
        else if (m_NetworkManager.IsServer)
        {
            GUILayout.Label("Host. Connect a client while the movers are moving.");
            if (GUILayout.Button("Teleport movers in place"))
            {
                TeleportAllMovers();
            }
        }
        else
        {
            GUILayout.Label(m_SyncDuration >= 0f
                ? $"Client. Sync window: {m_SyncDuration:F2} s"
                : "Client. Synchronizing...");
        }
        GUILayout.EndArea();
    }
}
