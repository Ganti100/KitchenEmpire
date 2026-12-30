using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KitchenEmpire.Tests
{
    /// <summary>
    /// Guards the project's architecture rules so a bad scene edit is caught
    /// automatically instead of in a manual playtest.
    /// </summary>
    public class ArchitectureTests
    {
        private const string BootstrapScene = "AppBootstrap";
        private const string PersistentScene = "PersistentUI";
        private const string RestaurantScene = "RestaurantRuntime";

        private static string FindScenePath(string sceneName)
        {
            return EditorBuildSettings.scenes
                .Select(s => s.path)
                .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == sceneName);
        }

        private static void OpenScene(string sceneName)
        {
            string path = FindScenePath(sceneName);
            if (path == null)
                Assert.Ignore($"Scene '{sceneName}' is not in Build Settings.");

            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        }

        [Test]
        public void BootstrapIsFirstSceneInBuild()
        {
            var first = EditorBuildSettings.scenes.FirstOrDefault(s => s.enabled);
            Assert.IsNotNull(first, "No enabled scenes in Build Settings.");
            Assert.AreEqual(BootstrapScene, Path.GetFileNameWithoutExtension(first.path));
        }

        [Test]
        public void PersistentUI_HasExactlyOneEventSystemAndAudioListener()
        {
            OpenScene(PersistentScene);
            Assert.AreEqual(1, Object.FindObjectsByType<EventSystem>(
                FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "EventSystem count");
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(
                FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "AudioListener count");
        }

        [Test]
        public void RestaurantRuntime_HasNoEventSystemOrAudioListener()
        {
            OpenScene(RestaurantScene);
            Assert.AreEqual(0, Object.FindObjectsByType<EventSystem>(
                FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "EventSystem count");
            Assert.AreEqual(0, Object.FindObjectsByType<AudioListener>(
                FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "AudioListener count");
        }

        [Test]
        public void RestaurantRuntime_BaristaHasNoNavMeshAgent()
        {
            OpenScene(RestaurantScene);
            var agents = Object.FindObjectsByType<UnityEngine.AI.NavMeshAgent>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            var bad = agents.Where(a => a.name.Contains("Barista")).ToArray();
            Assert.IsEmpty(bad, "Remove NavMeshAgent from: " +
                string.Join(", ", bad.Select(a => a.name)));
        }
    }
}
