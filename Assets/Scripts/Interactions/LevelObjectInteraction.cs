using Cinemachine;
using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelObjectInteraction : MonoBehaviour, IInteractable
{
    [SerializeField] private string loadToScene;
    [SerializeField] private float tpPlayerPosY = 3;
    private MeshRenderer meshRenderer;
    private Material originalMaterial;
    private Material cursedMaterial;
    private bool _isInteractable = true;

    public bool isInteractable() => _isInteractable;
    public string SceneToLoad => loadToScene;
    
    private void Awake()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        if (meshRenderer == null)
        {
            meshRenderer = GetComponentInChildren<MeshRenderer>();
        }
    }
    public void Interact()
    {
        LevelManager.Instance.SaveLastInteractArtifact(this.gameObject.GetComponent<LevelObjectInteraction>());
        LevelManager.Instance.ModifyFormerPositionForReturn(this.transform.position + (this.transform.forward * 3));
        Debug.Log($"Obje ile etkileşime geçildi {loadToScene} yükleniyor");

        StartCoroutine(LoadSceneAndTeleport());
        _isInteractable = false;

        if (loadToScene == "dolvarisScene")
        {
            GameManager.Instance.SetUIAndCamera(false);
            
            
        }
        else GameManager.Instance.SetUIAndCamera(true);
    }

    

    IEnumerator LoadSceneAndTeleport()
    {
        AsyncOperation asyncOperation = SceneManager.LoadSceneAsync(loadToScene, LoadSceneMode.Additive);
        LevelManager.Instance.ModifyCurrentLevelName(loadToScene);
        while (!asyncOperation.isDone)
        {
            yield return null;
        }

        Scene newlyLoadedScene = SceneManager.GetSceneByName(loadToScene);

        if (newlyLoadedScene.IsValid())
        {
            // Bu satır, Lighting (Fog dahil) ayarlarının bu sahneden alınmasını sağlar
            SceneManager.SetActiveScene(newlyLoadedScene);
        }

        TeleportPlayerToLevel();
    }
    private void TeleportPlayerToLevel()
    {
        var player = ThirdPersonController.Instance;
        GameObject spawnObj = GameObject.Find("PlayerSpawnPoint");
        Vector3 targetPos = Vector3.zero;
        if (spawnObj != null) targetPos = spawnObj.transform.position + new Vector3(0, tpPlayerPosY, 0);

        LevelManager.Instance.ActiveMuseum(false);
        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null)
        {
            cc.enabled = false;
        }

        player.transform.position = targetPos;

        if (cc != null)
        {
            cc.enabled = true;
        }

        
    }

    public void TeleportPlayerBack()
    {

    }

    public void ChangeMaterialOfArtifact(Material brokenMaterial)
    {
        if (meshRenderer == null)
        {
            meshRenderer = GetComponent<MeshRenderer>();
            if (meshRenderer == null) meshRenderer = GetComponentInChildren<MeshRenderer>();
        }
        cursedMaterial = brokenMaterial;
        if (meshRenderer != null)
        {
            if (originalMaterial == null)
            {
                originalMaterial = meshRenderer.material;
            }
            Debug.Log($"{gameObject.name} lanetleniyor (Material ekleniyor)...");
            /*List<Material> materialList = new List<Material>(meshRenderer.materials);
            materialList.Add(brokenMaterial);
            meshRenderer.materials = materialList.ToArray();*/
            meshRenderer.material = cursedMaterial;
        }
        else
        {
            Debug.LogError($"HATA: {gameObject.name} objesinde MeshRenderer bulunamadı! Material değiştirilemiyor.");
        }
    }
    public void SetDefaultMaterial()
    {
        /*if (meshRenderer != null)
        {
            List<Material> materialList = new List<Material>(meshRenderer.materials);
            bool materialFound = false;
            for (int i = materialList.Count - 1; i >= 0; i--)
            {
                if (materialList[i].name.StartsWith(cursedMaterial.name))
                {
                    materialList.RemoveAt(i);
                    break;
                }
            }

            if (materialFound)
            {
                meshRenderer.materials = materialList.ToArray();
            }

        }
        else
        {
            Debug.Log("Null");
        }*/
        if (meshRenderer != null && originalMaterial != null)
        {
            // Değişiklik 3: Yedeklediğimiz orijinal materyali geri yüklüyoruz.
            meshRenderer.material = originalMaterial;
            Debug.Log("Materyal normale döndü.");
        }
        else
        {
            Debug.LogWarning("Orijinal materyal bulunamadı veya renderer yok.");
        }
    }

    public void AppendLevelName(string levelName)
    {
        loadToScene = levelName;
    }
}
