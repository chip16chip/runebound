using System;
using System.Collections;
using Runebound.AI;
using UnityEngine;

namespace Runebound.Core
{
    public sealed class Day1LabRunner : MonoBehaviour
    {
        public RuneModelProbe modelProbe;
        IEnumerator Start()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-runebound-ai-probe") < 0) yield break;
            yield return null;
            var passed = 0;
            for (var index = 0; index < 6; index++)
            {
                if (modelProbe.RunSample(index)) passed++;
                yield return null;
            }
            Debug.Log($"[Runebound.AI] probe_complete passed={passed}/6");
            if (!Application.isEditor) Application.Quit(passed == 6 ? 0 : 1);
        }
    }
}
