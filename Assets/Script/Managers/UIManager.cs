using System.Collections.Generic;
using MoreMountains.Feedbacks;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [Header("Screens")]
    [SerializeField] private GameObject victoryScreen;
    [SerializeField] private GameObject defeatScreen;
    [SerializeField] private GameObject pauseScreen;
    [SerializeField] private GameObject settingsScreen;

    [Header("Audio")]
    [SerializeField] private MMF_Player victorySound;
    [SerializeField] private MMF_Player defeatSound;
    [SerializeField] private MMF_Player gameplaySound;

    [Header("HUD da Fila de Animais")]
    [SerializeField] private Transform queueContainer;
    [SerializeField] private GameObject slotPrefab;

    [Header("Destaque do Slot Selecionado")]
    [SerializeField] private Color normalSlotColor = new Color(0.2f, 0.2f, 0.2f, 0.7f);
    [SerializeField] private Color selectedColor = new Color(0.85f, 0.15f, 0.15f, 1f);
    [SerializeField] private float selectedScale = 1.12f;
   
    private bool isPaused = false;
    private bool levelEnded = false;

    private readonly List<GameObject> spawnedSlots = new List<GameObject>(); //Mantém as referências dos slots criados na ordem da fila
    private int currentSelectedIndex = -1;

    void OnEnable()
    {
        LevelExit.OnLevelCompleted += ShowVictoryScreen;
        FollowerManager.OnAnimalAddedToQueue += HandleAnimalAdded;
        //FollowerManager.OnAnimalRemovedFromQueue += HandleAnimalRemoved;
        FollowerManager.OnSelectedSlotChanged += HandleSelectedSlotChanged;
    }

    void OnDisable()            
    {
        LevelExit.OnLevelCompleted -= ShowVictoryScreen;
        FollowerManager.OnAnimalAddedToQueue -= HandleAnimalAdded;
        //FollowerManager.OnAnimalRemovedFromQueue -= HandleAnimalRemoved;
        FollowerManager.OnSelectedSlotChanged -= HandleSelectedSlotChanged;
    }

    void Start()
    {
        Time.timeScale = 1f;

        if (victoryScreen != null)
            victoryScreen.SetActive(false);

        if (defeatScreen != null)
            defeatScreen.SetActive(false);

        if (pauseScreen != null)
            pauseScreen.SetActive(false);

        if (settingsScreen != null)
            settingsScreen.SetActive(false);

        isPaused = false;
        levelEnded = false;

        if (queueContainer == null)
            Debug.LogWarning("Coloque o QueueContainer no Inspector do UIManager");

        if (slotPrefab == null)
            Debug.LogWarning("Coloque o SlotPrefab no Inspector do UIManager");
    }

    void ShowVictoryScreen()
    {
        levelEnded = true;
        isPaused = false;

        Time.timeScale = 0f;

        if (pauseScreen != null)
            pauseScreen.SetActive(false);

        if (settingsScreen != null)
            settingsScreen.SetActive(false);

        if (victoryScreen != null)
            victoryScreen.SetActive(true);

        gameplaySound?.StopFeedbacks();
        victorySound?.PlayFeedbacks();
    }

    public void ShowDefeatScreen()
    {
        levelEnded = true;
        isPaused = false;

        Time.timeScale = 0f;

        if (pauseScreen != null)
            pauseScreen.SetActive(false);

        if (settingsScreen != null)
            settingsScreen.SetActive(false);

        if (defeatScreen != null)
            defeatScreen.SetActive(true);

        gameplaySound?.StopFeedbacks();
        defeatSound?.PlayFeedbacks();
    }

    void HandleAnimalAdded(AnimalFollower animal)
    {
        if (animal == null || queueContainer == null || slotPrefab == null) return;

        //Cria o slot visual dentro do QueueHUD
        GameObject newSlot = Instantiate(slotPrefab, queueContainer);
        spawnedSlots.Add(newSlot);

        //Procura o filho específico do ícone do animal
        Transform iconChild = newSlot.transform.Find("Icon");
        Image iconImage = iconChild != null ? iconChild.GetComponent<Image>() : newSlot.GetComponent<Image>();

        if (iconImage != null)
        {
            if (animal.AnimalIcon != null)
            {
                iconImage.sprite = animal.AnimalIcon;
                iconImage.color = Color.white; //Mantém as cores originais da arte
                iconImage.enabled = true;
            }
            else
            {
                Debug.LogWarning($"Animal '{animal.name}' está sem AnimalIcon atribuído!");
                iconImage.enabled = false;
            }
        }

        RefreshSelectionVisuals();
    }

    /*void HandleAnimalRemoved(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= spawnedSlots.Count) return;

        GameObject slotToRemove = spawnedSlots[slotIndex];
        spawnedSlots.RemoveAt(slotIndex);

        if (slotToRemove != null)
        {
            Destroy(slotToRemove);
        }

        //Volta para seleção padrão (-1 -> vira 0 se ainda houver animais na fila)
        currentSelectedIndex = -1;
        RefreshSelectionVisuals();
    }*/

    void HandleSelectedSlotChanged(int newSelectedIndex)
    {
        currentSelectedIndex = newSelectedIndex;
        RefreshSelectionVisuals();
    }

    void RefreshSelectionVisuals()
    {
        //Se nenhum índice específico foi escolhido (-1) e há animais na fila, o 1º (índice 0) fica destacado por padrão
        int effectiveSelectedIndex = (currentSelectedIndex >= 0 && currentSelectedIndex < spawnedSlots.Count)
            ? currentSelectedIndex
            : (spawnedSlots.Count > 0 ? 0 : -1);

        for (int i = 0; i <spawnedSlots.Count; i++)
        {
            GameObject slot = spawnedSlots[i];
            if (slot == null) continue;

            bool isSelected = (i == effectiveSelectedIndex);

            //Muda a cor da imagem de fundo/borda do slot
            Transform highlightChild = slot.transform.Find("Highlight");
            if (highlightChild != null)
            {
                highlightChild.gameObject.SetActive(isSelected);

                Image highlightImage = highlightChild.GetComponent<Image>();
                if (highlightImage != null && isSelected)
                {
                    highlightImage.color = Color.white;
                }
            }

            // 2. Borda / base ("AnimalSlot") fica vermelha (selectedColor) quando selecionado
            Image slotBackground = slot.GetComponent<Image>();
            if (slotBackground != null)
            {
                slotBackground.color = isSelected ? selectedColor : normalSlotColor;
            }

            //Aumenta um pouquinho a escala do slot selecionado para dar destaque
            float targetScale = isSelected ? selectedScale : 1f;
            slot.transform.localScale = new Vector3(targetScale, targetScale, 1f);
        }
    }

    public void RestartLevel()
    {
        //Garante que o tempo volte ao normal caso você use Time.timeScale = 0 em algum pause
        Time.timeScale = 1f;

        //Pega o índice da cena atual e recarrega ela do zero
        int currentSceneIndex = SceneManager.GetActiveScene().buildIndex;
        SceneManager.LoadScene(currentSceneIndex);
    }
    
    public void NextLevel()
    {
        Time.timeScale = 1f;
        int currentSceneIndex = SceneManager.GetActiveScene().buildIndex;

        currentSceneIndex++;
        SceneManager.LoadScene(currentSceneIndex);
    }
    
    public void Menu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Menu");
    }

    public void PauseGame()
    {
        if (levelEnded || isPaused)
            return;

        isPaused = true;
        Time.timeScale = 0f;

        pauseScreen.SetActive(true);
    }

    public void ResumeGame()
    {
        isPaused = false;

        if (pauseScreen != null)
            pauseScreen.SetActive(false);

        if (settingsScreen != null)
            settingsScreen.SetActive(false);

        Time.timeScale = 1f;
    }

    public void OpenSettings()
    {
        if (settingsScreen != null)
            settingsScreen.SetActive(true);
        else
            Debug.LogWarning("Tela de configurações não foi atribuída!");
    }

    public void CloseSettings()
    {
        if (settingsScreen != null)
            settingsScreen.SetActive(false);
    }
}
