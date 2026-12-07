using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class UiPanelTransitionTest
{
    private readonly List<GameObject> created = new List<GameObject>();

    private class DisableCounter : MonoBehaviour
    {
        public int Disables;
        private void OnDisable() => Disables++;
    }

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;

        foreach (GameObject go in created)
        {
            if (go != null)
                Object.Destroy(go);
        }

        created.Clear();
    }

    private GameObject CreatePanel(bool withTransition)
    {
        GameObject panel = new GameObject("TestPanel", typeof(RectTransform));
        created.Add(panel);

        if (withTransition)
            panel.AddComponent<UiPanelTransition>();

        return panel;
    }

    [UnityTest]
    public IEnumerator Hide_DeactivatesAfterClose_EvenWhenPaused()
    {
        GameObject panel = CreatePanel(true);
        yield return null;

        Time.timeScale = 0f;
        UiPanelTransition.Hide(panel);
        yield return null;

        Assert.IsTrue(panel.activeSelf, "Đang đóng thì bảng vẫn hiện");
        Assert.IsFalse(panel.GetComponent<CanvasGroup>().blocksRaycasts, "Đang đóng thì không nhận click");

        yield return new WaitForSecondsRealtime(0.2f);

        Assert.IsFalse(panel.activeSelf, "Đóng xong (0.12s) phải tắt, kể cả khi timeScale = 0");
    }

    [UnityTest]
    public IEnumerator ShowDuringHide_EndsActive_AndChildrenReset()
    {
        GameObject panel = CreatePanel(true);
        GameObject child = new GameObject("Row");
        child.transform.SetParent(panel.transform, false);
        DisableCounter counter = child.AddComponent<DisableCounter>();
        yield return null;

        UiPanelTransition.Hide(panel);
        UiPanelTransition.Show(panel);

        yield return new WaitForSecondsRealtime(0.35f);

        UiPanelTransition transition = panel.GetComponent<UiPanelTransition>();
        Assert.IsTrue(panel.activeSelf, "Mở lại lúc đang đóng → bảng phải còn hiện");
        Assert.IsFalse(transition.IsHiding);
        Assert.AreEqual(1f, panel.transform.localScale.x, 0.01f, "Mở xong phải về đúng cỡ");
        Assert.AreEqual(1, counter.Disables, "Con phải được tắt rồi bật lại 1 lần để reset");
    }

    [UnityTest]
    public IEnumerator Show_BlocksRaycastsOnFirstFrame()
    {
        GameObject panel = CreatePanel(true);
        CanvasGroup group = panel.GetComponent<CanvasGroup>();
        panel.SetActive(false);
        group.blocksRaycasts = false;
        group.interactable = false;
        yield return null;

        UiPanelTransition.Show(panel);

        Assert.IsTrue(panel.activeSelf);
        Assert.IsTrue(group.blocksRaycasts, "Vừa mở đã phải bấm được (test Settings bấm slider sau 2 frame)");
        Assert.IsTrue(group.interactable);
    }

    [UnityTest]
    public IEnumerator Hide_WithoutComponent_DeactivatesImmediately()
    {
        GameObject panel = CreatePanel(false);
        yield return null;

        UiPanelTransition.Hide(panel);

        Assert.IsFalse(panel.activeSelf);
    }
}
