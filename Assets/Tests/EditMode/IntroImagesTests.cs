using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class IntroImagesTests
{
    [Test]
    public void AllFiveImagesExist()
    {
        for (int n = 1; n <= 5; n++)
        {
            string path = "Assets/Art/Intro/intro_" + n + ".png";
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);

            Assert.IsNotNull(sprite, "Thiếu tranh intro_" + n + ".png (hoặc chưa import thành Sprite) — tạo bằng ChatGPT rồi chạy Setup Intro Scene");
        }
    }
}
