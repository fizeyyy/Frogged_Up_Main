using UnityEngine;
using UnityEngine.UI;

namespace FrogGame
{
    /// <summary>One tab's content inside the bottom dock.</summary>
    public abstract class DockPage : MonoBehaviour
    {
        private static readonly Vector3[] Corners = new Vector3[4];

        [SerializeField] private string title;

        protected UIContext Context { get; private set; }
        protected BottomDock Dock { get; private set; }

        public string Title => title;
        /// <summary>Short text next to the buy amount, such as free frog spots.</summary>
        public virtual string Subtitle => "";
        /// <summary>True when the Buy x10 button applies to this page.</summary>
        public virtual bool UsesBuyAmount => false;
        /// <summary>Shown on the tab's badge.</summary>
        public abstract int CountAffordable();
        /// <summary>The buy button a tutorial hint points at, or null when none is visible.</summary>
        public virtual RectTransform FindTutorialTarget() => null;

        public void Initialize(UIContext context, BottomDock dock)
        {
            Context = context;
            Dock = dock;
            OnInitialize();
            gameObject.SetActive(false);
        }

        /// <summary>True when the button is inside the scroll view, not scrolled out of sight.</summary>
        protected static bool IsVisible(RectTransform target)
        {
            ScrollRect scroll = target.GetComponentInParent<ScrollRect>();
            RectTransform viewport = scroll == null ? null : scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
            if (viewport == null) return true;
            viewport.GetWorldCorners(Corners);
            Vector3 centre = target.TransformPoint(target.rect.center);
            return centre.y > Corners[0].y && centre.y < Corners[1].y;
        }

        protected abstract void OnInitialize();
        public abstract void Refresh();
    }
}
