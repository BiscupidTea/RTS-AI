using System;
using System.Collections.Generic;

namespace CitosIALib.Tools
{
 public class PriorityQueue<TElement, TPriority>
        where TPriority : IComparable<TPriority>
    {
        private List<(TElement Element, TPriority Priority)> heap;

        public int Count => heap.Count;

        public PriorityQueue()
        {
            heap = new List<(TElement, TPriority)>();
        }

        public void Enqueue(TElement element, TPriority priority)
        {
            heap.Add((element, priority));
            HeapifyUp(heap.Count - 1);
        }

        public TElement Dequeue()
        {
            (TElement Element, TPriority Priority) root = heap[0];
            (TElement Element, TPriority Priority) last = heap[heap.Count - 1];

            heap[0] = last;
            heap.RemoveAt(heap.Count - 1);

            if (heap.Count > 0)
            {
                HeapifyDown(0);
            }

            return root.Element;
        }

        private void HeapifyUp(int index)
        {
            while (index > 0)
            {
                int parentIndex = (index - 1) / 2;

                if (heap[index].Priority.CompareTo(heap[parentIndex].Priority) >= 0)
                    break;

                Swap(index, parentIndex);
                index = parentIndex;
            }
        }

        private void HeapifyDown(int index)
        {
            int lastIndex = heap.Count - 1;

            while (true)
            {
                int leftChild = index * 2 + 1;
                int rightChild = index * 2 + 2;
                int smallest = index;

                if (leftChild <= lastIndex &&
                    heap[leftChild].Priority.CompareTo(heap[smallest].Priority) < 0)
                {
                    smallest = leftChild;
                }

                if (rightChild <= lastIndex &&
                    heap[rightChild].Priority.CompareTo(heap[smallest].Priority) < 0)
                {
                    smallest = rightChild;
                }

                if (smallest == index)
                    break;

                Swap(index, smallest);
                index = smallest;
            }
        }

        private void Swap(int a, int b)
        {
            (TElement Element, TPriority Priority) temp = heap[a];
            heap[a] = heap[b];
            heap[b] = temp;
        }
    }
}