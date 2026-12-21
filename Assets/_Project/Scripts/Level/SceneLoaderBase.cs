using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Общая часть лифтов: триггер присутствия игрока и асинхронная загрузка сцены с прогресс-баром.</summary>
public abstract class SceneLoaderBase : MonoBehaviour
{
    public GameObject loadingUI; // экран загрузки (может быть null)
    [FormerlySerializedAs("progres")] public Slider progressBar; // прогресс-бар (может быть null)

    private readonly HashSet<Collider> occupants = new();
    protected bool playerInElevator;
    private bool isLoading;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) occupants.Add(other);
        playerInElevator = occupants.Count != 0;
    }

    private void OnTriggerExit(Collider other)
    {
        occupants.Remove(other);
        playerInElevator = occupants.Count != 0;
    }

    private void Update()
    {
        if (isLoading || occupants.Count == 0) return;
        occupants.RemoveWhere(static c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);
        playerInElevator = occupants.Count != 0;
        if (!playerInElevator || !CanEnter() || !CanDepart()) return;
        int target = TargetSceneIndex;
        if (target < 0 || target >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.LogError($"[{name}] Индекс сцены лифта вне Build Settings: {target}.", this);
            enabled = false;
            return;
        }

        isLoading = true;
        OnBeforeLoad();
        StartCoroutine(LoadSceneAsync(target));
    }

    /// <summary>Индекс сцены в Build Settings, которую грузит этот лифт.</summary>
    protected abstract int TargetSceneIndex { get; }

    /// <summary>Разрешён ли отъезд с точки зрения условий магазина/этажа (проверяется каждый кадр, пока игрок в лифте).</summary>
    protected virtual bool CanEnter() => true;

    /// <summary>Можно ли ехать (условия этажа).</summary>
    protected abstract bool CanDepart();

    /// <summary>Подготовка GameState перед загрузкой.</summary>
    protected virtual void OnBeforeLoad() { }

    private IEnumerator LoadSceneAsync(int sceneIndex)
    {
        if (loadingUI != null) loadingUI.SetActive(true);
        var overlay = loadingUI == null ? TowerLoadingDisplay.Create(sceneIndex) : null;

        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneIndex);
        while (!operation.isDone)
        {
            float progress = Mathf.Clamp01(operation.progress / .9f);
            if (progressBar != null) progressBar.value = progress;
            overlay?.SetProgress(progress);
            yield return null;
        }
    }
}
