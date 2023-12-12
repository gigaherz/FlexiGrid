using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static Gigaherz.FlexiGrid.FlexiGridLayoutGroup;

namespace Gigaherz.FlexiGrid
{
    [RequireComponent(typeof(RectTransform))]
    public class FlexiGridFitter : MonoBehaviour
    {
        public string areaName;

        public FlexiGridLayoutGroup.Area m_Area;
        public FlexiGridLayoutGroup.Area area
        {
            get => m_Area;
            set => SetProperty1(ref m_Area, value);
        }

        private RectTransform m_RectTransform;
        internal RectTransform rectTransform
        {
            get
            {
                if (m_RectTransform == null)
                {
                    if (!TryGetComponent(out m_RectTransform))
                    {
                        throw new InvalidOperationException("No RectTransform present in GameObject " + name);
                    }
                }
                return m_RectTransform;
            }
        }

        private bool m_InitializedGridParent = false;
        private FlexiGridLayoutGroup m_GridParent = null;

        private void OnTransformParentChanged()
        {
            m_InitializedGridParent = false;
        }

        protected void SetProperty1<T>(ref T field, T value)
            where T : ChangeNotifierBase
        {
            SetProperty(ref field, value);
            field.setDirtyCallback = this.SetDirty;
        }

        protected void SetProperty<T>(ref T field, T value)
        {
            field = value;
            SetDirty();
        }

        private void SetDirty()
        {
            if (!m_InitializedGridParent)
            {
                m_GridParent = transform.parent.GetComponent<FlexiGridLayoutGroup>();
            }
            if (m_GridParent != null)
            {
                m_GridParent.NotifyDirty();
            }
        }
    }
}
