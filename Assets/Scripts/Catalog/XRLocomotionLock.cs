using System.Collections.Generic;
using UnityEngine;

namespace Catalog
{
    /// <summary>
    /// Pausa providers de movimento e giro enquanto um item é colocado ou girado.
    /// Usa os nomes dos tipos para não acoplar o catálogo a uma classe específica
    /// da versão do XR Interaction Toolkit.
    /// </summary>
    public class XRLocomotionLock : MonoBehaviour
    {
        private readonly List<Behaviour> _lockedProviders = new List<Behaviour>();
        private int _lockCount;

        public void BeginLock()
        {
            _lockCount++;
            if (_lockCount > 1) return;

            _lockedProviders.Clear();
            foreach (var behaviour in FindObjectsByType<Behaviour>(FindObjectsSortMode.None))
            {
                if (behaviour == null || !behaviour.enabled) continue;
                if (!IsLocomotionProvider(behaviour.GetType().Name)) continue;

                _lockedProviders.Add(behaviour);
                behaviour.enabled = false;
            }
        }

        public void EndLock()
        {
            if (_lockCount <= 0) return;
            _lockCount--;
            if (_lockCount > 0) return;

            foreach (var provider in _lockedProviders)
            {
                if (provider != null) provider.enabled = true;
            }
            _lockedProviders.Clear();
        }

        private static bool IsLocomotionProvider(string typeName)
        {
            return typeName.Contains("MoveProvider") ||
                   typeName.Contains("TurnProvider") ||
                   typeName.Contains("TeleportationProvider") ||
                   typeName.Contains("GrabMoveProvider") ||
                   typeName.Contains("ClimbProvider");
        }
    }
}
