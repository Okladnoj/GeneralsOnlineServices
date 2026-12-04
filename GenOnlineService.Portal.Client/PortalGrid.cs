/*
**    GeneralsOnline Game Services - Backend Services for Command & Conquer Generals Online: Zero Hour
**    Copyright (C) 2025  GeneralsOnline Development Team
**
**    This program is free software: you can redistribute it and/or modify
**    it under the terms of the GNU Affero General Public License as
**    published by the Free Software Foundation, either version 3 of the
**    License, or (at your option) any later version.
**
**    This program is distributed in the hope that it will be useful,
**    but WITHOUT ANY WARRANTY; without even the implied warranty of
**    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
**    GNU Affero General Public License for more details.
**
**    You should have received a copy of the GNU Affero General Public License
**    along with this program.  If not, see <https://www.gnu.org/licenses/>.
*/

using BlazorBlueprint.Components;
using BlazorBlueprint.Primitives.DataGrid;
using Microsoft.AspNetCore.Components;

namespace GenOnlineService.Portal.Client
{
	// One page of an /api/v1 list: Total comes from X-Total and stays null when the host does not count, HasNext from X-Next-Page
	public sealed record PortalPage<T>(IReadOnlyList<T> Items, int? Total, bool HasNext);

	public static class PortalGrid
	{
		public const int PageSize = 25;

		public static readonly int[] PageSizes = [25, 50, 100];

		// BbDataTable pages client side even when its pager is hidden
		public const int AllRows = 1000;

		public static int CountOf(DataGridRequest request) => request.Count ?? PageSize;

		// An uncounted list grows by one page at a time while the host reports a next page
		public static DataGridResult<T> Result<T>(int start, int count, PortalPage<T>? page)
		{
			if (page == null)
			{
				return new DataGridResult<T> { Items = [], TotalItemCount = start };
			}
			int total = page.Total ?? start + page.Items.Count + (page.HasNext ? count : 0);
			return new DataGridResult<T> { Items = page.Items.ToList(), TotalItemCount = Math.Max(total, start + page.Items.Count) };
		}

		public static DataGridResult<T> Result<T>(DataGridRequest request, PortalPage<T>? page) => Result(request.StartIndex, CountOf(request), page);

		public static int PageCount(int total, int size) => Math.Max(1, (total + size - 1) / Math.Max(1, size));

		// Page numbers around the current page with null for each gap, as 1 … 4 5 6 … 28, so the pager keeps one width while it moves
		public static IReadOnlyList<int?> PageWindow(int current, int pages)
		{
			if (pages < 1)
			{
				return [];
			}
			current = Math.Clamp(current, 1, pages);
			int low = current <= 4 ? 1 : current >= pages - 3 ? Math.Max(1, pages - 4) : current - 1;
			int high = current <= 4 ? Math.Min(pages, 5) : current >= pages - 3 ? pages : current + 1;

			List<int?> window = [];
			int previous = 0;
			foreach (int page in Enumerable.Range(low, high - low + 1).Prepend(1).Append(pages).Distinct())
			{
				if (page - previous == 2)
				{
					window.Add(previous + 1);
				}
				else if (page - previous > 2)
				{
					window.Add(null);
				}
				window.Add(page);
				previous = page;
			}
			return window;
		}

		// An uncounted list reads as "of many" while the host reports a next page, and its last page knows its own end
		public static string Showing(int page, int size, int shown, int? total, bool hasNext, string beyond = "many")
		{
			if (shown <= 0)
			{
				return "";
			}
			int first = (Math.Max(1, page) - 1) * size + 1;
			int last = first + shown - 1;
			string of = total is int count ? PortalText.Count(count) : hasNext ? beyond : PortalText.Count(last);
			return $"Showing {PortalText.Count(first)}-{PortalText.Count(last)} of {of}";
		}

		// The page position lives in the pager, and an empty list leaves the words to its empty state
		public static string Summary(int page, int size, int shown, int? total, bool hasNext, string one, string many, string beyond = "many")
		{
			if (total is int count)
			{
				return count == 0 ? "" : $"{PortalText.Count(count)} {(count == 1 ? one : many)}";
			}
			if (page <= 1 && !hasNext)
			{
				return shown <= 0 ? "" : $"{PortalText.Count(shown)} {(shown == 1 ? one : many)}";
			}
			return beyond == "many" ? $"Page {page}" : $"{beyond} {many}";
		}
	}

	// Paging of one BbDataGrid that keeps the page and page size in the address, so Back lands on the same page
	public sealed class PortalPaging<T> where T : class
	{
		private readonly NavigationManager m_navigation;
		private readonly string m_pageKey;
		private readonly string m_sizeKey;
		private bool m_outOfRange;

		// A prefix keeps a second paged list on the same page at its own address keys, as reportpage and reportsize
		public PortalPaging(NavigationManager navigation, string prefix = "")
		{
			m_navigation = navigation;
			m_pageKey = prefix + "page";
			m_sizeKey = prefix + "size";
			(int page, int size) = Address();
			State.Pagination.PageSize = size;
			State.Pagination.CurrentPage = page;
		}

		public DataGridState<T> State { get; } = new DataGridState<T>();

		public BlazorBlueprint.Components.BbDataGrid<T>? Grid { get; set; }

		public int Page => State.Pagination.CurrentPage;

		public int Size => State.Pagination.PageSize;

		public bool Loaded { get; private set; }

		public int Shown { get; private set; }

		// Null when the host does not count the list
		public int? Total { get; private set; }

		public bool HasNext { get; private set; }

		public bool HasPrevious => Page > 1;

		public bool CanGoNext => Total is int total ? Page < PortalGrid.PageCount(total, Size) : HasNext;

		public event Action? Changed;

		// The grid loader returns through here, so the pagers see what the host answered
		public DataGridResult<T> Take(DataGridRequest request, PortalPage<T>? page)
		{
			Loaded = page != null;
			Shown = page?.Items.Count ?? 0;
			Total = page?.Total;
			HasNext = page?.HasNext ?? false;
			m_outOfRange = Loaded && Shown == 0 && Page > 1;
			Changed?.Invoke();
			return PortalGrid.Result(request, page);
		}

		public async Task GoToAsync(int page)
		{
			State.Pagination.CurrentPage = Math.Max(1, page);
			WriteAddress();
			if (Grid != null)
			{
				await Grid.RefreshDataAsync();
			}
		}

		// The first row on screen stays on screen when the page size changes
		public Task ResizeAsync(int size)
		{
			int first = (Page - 1) * Size;
			State.Pagination.PageSize = size;
			return GoToAsync(first / size + 1);
		}

		// A filter change starts on page 1, and a page that navigates for its filters also puts page = null in the new address
		public void Reset()
		{
			State.Pagination.CurrentPage = 1;
			WriteAddress();
		}

		// An address page past the end, as after rows were removed, moves to the last page that has rows
		internal async Task SettleAsync()
		{
			if (!m_outOfRange)
			{
				return;
			}
			m_outOfRange = false;
			await GoToAsync(Total is int total ? PortalGrid.PageCount(total, Size) : 1);
		}

		// Back and Forward within the same page change only the address, so the grid follows it here
		internal async Task FollowAddressAsync()
		{
			(int page, int size) = Address();
			if (page == Page && size == Size)
			{
				return;
			}
			State.Pagination.PageSize = size;
			State.Pagination.CurrentPage = page;
			if (Grid != null)
			{
				await Grid.RefreshDataAsync();
			}
		}

		private (int Page, int Size) Address()
		{
			System.Collections.Specialized.NameValueCollection query = System.Web.HttpUtility.ParseQueryString(new Uri(m_navigation.Uri).Query);
			int page = Int32.TryParse(query[m_pageKey], out int p) && p > 0 ? p : 1;
			int size = Int32.TryParse(query[m_sizeKey], out int s) && PortalGrid.PageSizes.Contains(s) ? s : PortalGrid.PageSize;
			return (page, size);
		}

		private void WriteAddress()
		{
			if (Address() == (Page, Size))
			{
				return;
			}
			m_navigation.NavigateTo(m_navigation.GetUriWithQueryParameters(new Dictionary<string, object?>
			{
				[m_pageKey] = Page > 1 ? Page : null,
				[m_sizeKey] = Size != PortalGrid.PageSize ? Size : null
			}), replace: true);
		}
	}
}
