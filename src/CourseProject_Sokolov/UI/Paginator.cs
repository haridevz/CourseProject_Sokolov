using System;
using System.Configuration;
using System.Data;
using System.Windows.Forms;

namespace CourseProject_Sokolov.UI
{
    internal sealed class Paginator
    {
        private readonly DataView _view;
        private int _pageIndex;

        public Paginator(DataView view, int pageSize = 0)
        {
            if (view == null) throw new ArgumentNullException("view");
            _view = view;
            PageSize = pageSize > 0 ? pageSize : DefaultPageSize();
        }

        public int PageSize { get; private set; }

        public int PageNumber
        {
            get { return PageCount == 0 ? 0 : _pageIndex + 1; }
        }

        public int PageCount
        {
            get
            {
                int total = _view.Count;
                if (total == 0) return 0;
                return (total + PageSize - 1) / PageSize;
            }
        }

        public int FilteredCount
        {
            get { return _view.Count; }
        }

        public int TotalCount
        {
            get { return _view.Table == null ? 0 : _view.Table.Rows.Count; }
        }

        public bool HasPrevious
        {
            get { return _pageIndex > 0; }
        }

        public bool HasNext
        {
            get { return _pageIndex + 1 < PageCount; }
        }

        public void First() { _pageIndex = 0; }
        public void Previous() { if (HasPrevious) _pageIndex--; }
        public void Next() { if (HasNext) _pageIndex++; }
        public void Last() { _pageIndex = Math.Max(0, PageCount - 1); }

        public void GoTo(int pageNumber)
        {
            int index = pageNumber - 1;
            if (index < 0) index = 0;
            if (index >= PageCount) index = Math.Max(0, PageCount - 1);
            _pageIndex = index;
        }

        public DataTable CurrentPage()
        {
            if (_pageIndex >= PageCount)
                _pageIndex = Math.Max(0, PageCount - 1);

            DataTable page = _view.Table.Clone();
            int start = _pageIndex * PageSize;
            int end = Math.Min(start + PageSize, _view.Count);

            for (int i = start; i < end; i++)
                page.ImportRow(_view[i].Row);

            return page;
        }

        public string Describe()
        {
            if (FilteredCount == 0)
                return "Записей не найдено (всего в базе: " + TotalCount + ")";

            int shown = Math.Min(PageSize, FilteredCount - _pageIndex * PageSize);
            string text = "Страница " + PageNumber + " из " + PageCount +
                          " · показано " + shown + " из " + FilteredCount;
            if (FilteredCount != TotalCount)
                text += " (всего в базе: " + TotalCount + ")";
            return text;
        }

        public void BindButtons(Button previous, Button next)
        {
            if (previous != null) previous.Enabled = HasPrevious;
            if (next != null) next.Enabled = HasNext;
        }

        private static int DefaultPageSize()
        {
            int size;
            if (int.TryParse(ConfigurationManager.AppSettings["PageSize"], out size) && size > 0)
                return size;
            return 20;
        }
    }
}
