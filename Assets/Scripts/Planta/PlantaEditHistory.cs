using System.Collections.Generic;
using UnityEngine;

namespace Planta
{
    public class PlantaEditHistory
    {
        private struct TransformCommand
        {
            public Transform target;
            public Vector3 beforePosition;
            public Quaternion beforeRotation;
            public Vector3 afterPosition;
            public Quaternion afterRotation;
        }

        private readonly Stack<TransformCommand> _undo = new Stack<TransformCommand>();
        private readonly Stack<TransformCommand> _redo = new Stack<TransformCommand>();

        public bool CanUndo => _undo.Count > 0;
        public bool CanRedo => _redo.Count > 0;

        public void PushTransform(Transform target, Vector3 beforePosition, Quaternion beforeRotation)
        {
            if (target == null) return;
            if ((target.position - beforePosition).sqrMagnitude < 0.000001f &&
                Quaternion.Angle(target.rotation, beforeRotation) < 0.01f) return;

            _undo.Push(new TransformCommand
            {
                target = target,
                beforePosition = beforePosition,
                beforeRotation = beforeRotation,
                afterPosition = target.position,
                afterRotation = target.rotation
            });
            _redo.Clear();
        }

        public bool Undo()
        {
            if (_undo.Count == 0) return false;
            TransformCommand command = _undo.Pop();
            if (command.target == null) return false;

            command.target.SetPositionAndRotation(command.beforePosition, command.beforeRotation);
            _redo.Push(command);
            Physics.SyncTransforms();
            return true;
        }

        public bool Redo()
        {
            if (_redo.Count == 0) return false;
            TransformCommand command = _redo.Pop();
            if (command.target == null) return false;

            command.target.SetPositionAndRotation(command.afterPosition, command.afterRotation);
            _undo.Push(command);
            Physics.SyncTransforms();
            return true;
        }
    }
}
