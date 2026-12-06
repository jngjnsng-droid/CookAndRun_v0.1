using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// EditMode UnityTest 러너에는 실제 에디터 프레임을 전달한다. 씬 로드와 하위 대기 루틴도 끝까지 진행한다.
static class StudioTestSteps
{
    public static IEnumerable<object> Frames(IEnumerator root)
    {
        var stack = new Stack<IEnumerator>();
        stack.Push(root);
        try
        {
            while (stack.Count != 0)
            {
                var current = stack.Peek();
                if (!current.MoveNext())
                {
                    stack.Pop();
                    (current as System.IDisposable)?.Dispose();
                    continue;
                }
                if (current.Current is AsyncOperation loading)
                {
                    while (!loading.isDone) yield return null;
                }
                else if (current.Current is IEnumerator child) stack.Push(child);
                else yield return current.Current;
            }
        }
        finally
        {
            while (stack.Count != 0) (stack.Pop() as System.IDisposable)?.Dispose();
        }
    }
}
