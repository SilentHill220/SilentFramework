using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace SilentHill.Sample
{
    public sealed class TestLoadUI : MonoBehaviour
    {
        [SerializeField] private AddressablesMassSpawner _spawner;
        [SerializeField] private Button _btnCreate;
        [SerializeField] private Button _btnRelease;

        private void Awake()
        {
            if (_btnCreate != null) _btnCreate.onClick.AddListener(OnCreateClicked);
            if (_btnRelease != null) _btnRelease.onClick.AddListener(OnReleaseClicked);
        }

        private async void OnCreateClicked()
        {
            if (_spawner != null)
            {
                await _spawner.SpawnBatchAsync();
            }
        }

        private void OnReleaseClicked()
        {
            if (_spawner != null)
            {
                _spawner.ReleaseAll();
            }
        }
    }
}


