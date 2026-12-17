using System;
using UnityEngine;

namespace PocketMatch.Diagnostics
{
    [AttributeUsage(AttributeTargets.Method, Inherited = true, AllowMultiple = false)]
    public class ButtonAttribute : PropertyAttribute { }
}
