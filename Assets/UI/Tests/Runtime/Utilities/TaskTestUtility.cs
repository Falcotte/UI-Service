using System;
using System.Collections;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;
using NUnit.Framework;

namespace AngryKoala.UI.Tests
{
    public static class TaskTestUtility
    {
        private const int _maxFrames = 600;

        public static IEnumerator Await(Task task)
        {
            var frameCount = 0;

            while (!task.IsCompleted)
            {
                if (frameCount >= _maxFrames)
                {
                    Assert.Fail($"The task did not complete within {_maxFrames} frames.");
                }

                frameCount++;
                yield return null;
            }
        }

        public static IEnumerator AwaitSuccess(Task task)
        {
            yield return Await(task);

            if (task.IsFaulted)
            {
                ExceptionDispatchInfo.Capture(task.Exception.GetBaseException()).Throw();
            }

            if (task.IsCanceled)
            {
                Assert.Fail("The task was cancelled.");
            }
        }

        public static bool WasCancelled(Task task)
        {
            if (task.IsCanceled)
            {
                return true;
            }

            return task.IsFaulted && task.Exception.GetBaseException() is OperationCanceledException;
        }
    }
}
