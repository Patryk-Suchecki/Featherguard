using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Featherguard.EditorTools
{
    public static class AnimatorBuilder
    {
        static readonly string[] States = { "Idle", "Attack", "Cast", "Hit", "Death", "Victory" };
        static readonly string[] OptionalStates = { "Rage", "Sit" };
        static readonly string[] ReturnToIdle = { "Attack", "Cast", "Hit", "Rage" };

        public static AnimatorController Build(string model)
        {
            Seeder.EnsureFolder(ContentPaths.Animation);
            string fbx = $"{ContentPaths.Characters}/{model}.fbx";
            string path = $"{ContentPaths.Animation}/{model}.controller";
            var clips = AssetDatabase.LoadAllAssetsAtPath(fbx)
                .OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__"))
                .ToDictionary(c => c.name);
            var names = States.Concat(OptionalStates.Where(clips.ContainsKey)).ToList();
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing != null && IsUpToDate(existing, names, clips)) return existing;

            var controller = existing ?? AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;
            foreach (var child in machine.states.ToArray())
                machine.RemoveState(child.state);

            var states = new Dictionary<string, AnimatorState>();
            for (int i = 0; i < names.Count; i++)
            {
                var state = machine.AddState(names[i], new Vector3(300f, 60f * i, 0f));
                state.motion = clips[names[i]];
                states[names[i]] = state;
            }
            machine.defaultState = states["Idle"];

            foreach (var name in ReturnToIdle.Where(states.ContainsKey))
            {
                var transition = states[name].AddTransition(states["Idle"]);
                transition.hasExitTime = true;
                transition.exitTime = 0.95f;
                transition.duration = 0.1f;
                transition.hasFixedDuration = true;
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }

        static bool IsUpToDate(AnimatorController controller, IReadOnlyCollection<string> names, IReadOnlyDictionary<string, AnimationClip> clips)
        {
            var states = controller.layers[0].stateMachine.states.Select(s => s.state).ToList();
            return states.Count == names.Count && names.All(name =>
                states.Any(s => s.name == name && clips.TryGetValue(name, out var clip) && s.motion == clip));
        }
    }
}
