/* ==========================================================================
   MATERIAL DESIGN 3 JAVASCRIPT
   Trường Đại học Lâm nghiệp - Quản lý Đề thi
   ========================================================================== */

document.addEventListener('DOMContentLoaded', function () {
    // 1. Sidebar Toggle (Mobile & Desktop)
    const sidebarToggle = document.getElementById('mdSidebarToggle');
    const sidebar = document.querySelector('.md-sidebar');
    const backdrop = document.getElementById('mdBackdrop');

    if (sidebarToggle && sidebar) {
        sidebarToggle.addEventListener('click', function () {
            if (window.innerWidth <= 992) {
                sidebar.classList.toggle('open');
                if (backdrop) backdrop.classList.toggle('active');
            } else {
                document.body.classList.toggle('no-sidebar');
            }
        });
    }

    if (backdrop && sidebar) {
        backdrop.addEventListener('click', function () {
            sidebar.classList.remove('open');
            backdrop.classList.remove('active');
        });
    }

    // 2. Auto-highlight current navigation item
    const currentPath = window.location.pathname.toLowerCase().replace(/\/$/, "");
    const navItems = document.querySelectorAll('.md-nav-item');
    let bestMatch = null;
    let maxMatchLen = -1;

    navItems.forEach(item => {
        item.classList.remove('active');
        let href = item.getAttribute('href');
        if (!href) return;
        href = href.toLowerCase().replace(/\/$/, "");

        if (currentPath === href) {
            bestMatch = item;
            maxMatchLen = 9999; // exact match wins
        } else if (href && href !== "" && currentPath.startsWith(href + "/") && href.length > maxMatchLen && maxMatchLen < 9999) {
            bestMatch = item;
            maxMatchLen = href.length;
        }
    });

    if (!bestMatch && (currentPath === "" || currentPath === "/home")) {
        navItems.forEach(item => {
            const href = (item.getAttribute('href') || '').toLowerCase().replace(/\/$/, "");
            if (href === "" || href === "/home" || href === "/home/index") {
                bestMatch = item;
            }
        });
    }

    if (bestMatch) {
        bestMatch.classList.add('active');
    }

    // 3. Auto-dismiss alerts after 5 seconds
    const alerts = document.querySelectorAll('.md-alert-auto-dismiss');
    alerts.forEach(alert => {
        setTimeout(() => {
            alert.style.transition = 'opacity 0.5s ease, transform 0.5s ease';
            alert.style.opacity = '0';
            alert.style.transform = 'translateY(-10px)';
            setTimeout(() => alert.remove(), 500);
        }, 5000);
    });

    // 4. Khởi tạo tính năng tìm kiếm gõ lọc (Searchable Select / Combobox)
    initSearchableSelects();
});

// Helper loại bỏ dấu tiếng Việt chuẩn
function removeVietnameseAccents(str) {
    if (!str) return '';
    return str.normalize('NFD')
              .replace(/[\u0300-\u036f]/g, '')
              .replace(/đ/g, 'd').replace(/Đ/g, 'D')
              .toLowerCase()
              .trim();
}

function initSearchableSelects() {
    const selects = document.querySelectorAll('select.md-select-search, select[data-search="true"]');
    selects.forEach(select => {
        if (select.dataset.searchableInitialized === 'true') return;
        select.dataset.searchableInitialized = 'true';

        // Ẩn select gốc
        select.style.display = 'none';

        // Tạo wrapper
        const wrapper = document.createElement('div');
        wrapper.className = 'md-searchable-wrapper';

        // Tạo control (input + icon mũi tên)
        const control = document.createElement('div');
        control.className = 'md-searchable-control';

        const input = document.createElement('input');
        input.type = 'text';
        input.className = 'md-input md-searchable-input';
        input.autocomplete = 'off';

        // Lấy placeholder từ option đầu tiên
        let placeholder = 'Gõ để tìm kiếm...';
        if (select.options.length > 0 && select.options[0].value === '') {
            placeholder = select.options[0].text.replace(/^--\s*/, '').replace(/\s*--$/, '');
        }
        input.placeholder = placeholder;

        // Cập nhật giá trị hiển thị ban đầu
        const updateInputTextFromSelect = () => {
            const selectedOpt = select.options[select.selectedIndex];
            if (selectedOpt && selectedOpt.value !== '') {
                input.value = selectedOpt.text;
            } else {
                input.value = '';
            }
        };
        updateInputTextFromSelect();

        const arrow = document.createElement('span');
        arrow.className = 'material-symbols-outlined md-searchable-arrow';
        arrow.textContent = 'arrow_drop_down';
        arrow.title = 'Bấm để xem danh sách';
        arrow.addEventListener('click', function (e) {
            e.stopPropagation();
            if (dropdown.classList.contains('open')) {
                closeDropdown();
            } else {
                input.focus();
            }
        });

        control.appendChild(input);
        control.appendChild(arrow);
        wrapper.appendChild(control);

        // Tạo dropdown menu
        const dropdown = document.createElement('div');
        dropdown.className = 'md-searchable-dropdown';
        wrapper.appendChild(dropdown);

        // Chèn wrapper vào DOM ngay trước select, và đưa select vào trong wrapper
        select.parentNode.insertBefore(wrapper, select);
        wrapper.appendChild(select);

        // Render danh sách theo từ khóa tìm kiếm
        function renderItems(filterText) {
            dropdown.innerHTML = '';
            const query = removeVietnameseAccents(filterText);
            let matchCount = 0;

            for (let i = 0; i < select.options.length; i++) {
                const opt = select.options[i];
                if (opt.value === '' && select.options.length > 1) {
                    continue; // Bỏ qua option rỗng placeholder khi lọc
                }

                const optTextClean = removeVietnameseAccents(opt.text);
                const isMatch = (query === '' || optTextClean.includes(query));

                if (isMatch) {
                    matchCount++;
                    const item = document.createElement('div');
                    item.className = 'md-searchable-item' + (opt.selected ? ' selected' : '');
                    
                    const spanText = document.createElement('span');
                    spanText.textContent = opt.text;
                    item.appendChild(spanText);

                    if (opt.selected) {
                        const iconCheck = document.createElement('span');
                        iconCheck.className = 'material-symbols-outlined text-primary';
                        iconCheck.style.fontSize = '16px';
                        iconCheck.textContent = 'check';
                        item.appendChild(iconCheck);
                    }

                    item.addEventListener('mousedown', function (e) {
                        e.preventDefault(); // Tránh blur input trước khi chọn
                        select.selectedIndex = i;
                        updateInputTextFromSelect();
                        closeDropdown();
                        select.dispatchEvent(new Event('change', { bubbles: true }));
                        select.dispatchEvent(new Event('input', { bubbles: true }));
                    });

                    dropdown.appendChild(item);
                }
            }

            if (matchCount === 0) {
                const empty = document.createElement('div');
                empty.className = 'md-searchable-empty';
                empty.textContent = 'Không tìm thấy kết quả liên quan.';
                dropdown.appendChild(empty);
            }
        }

        function openDropdown() {
            document.querySelectorAll('.md-searchable-dropdown.open').forEach(d => {
                if (d !== dropdown) d.classList.remove('open');
            });
            document.querySelectorAll('.md-searchable-wrapper.is-open').forEach(w => {
                if (w !== wrapper) w.classList.remove('is-open');
            });
            dropdown.classList.add('open');
            wrapper.classList.add('is-open');
            
            // Luôn hiển thị đầy đủ tất cả các lựa chọn khi mở danh sách
            renderItems('');

            // Cuộn đến mục đang được chọn nếu có
            const selectedItem = dropdown.querySelector('.md-searchable-item.selected');
            if (selectedItem) {
                selectedItem.scrollIntoView({ block: 'nearest' });
            }
        }

        function closeDropdown() {
            dropdown.classList.remove('open');
            wrapper.classList.remove('is-open');
            updateInputTextFromSelect();
        }

        // Sự kiện trên input
        input.addEventListener('focus', function () {
            openDropdown();
            this.select();
        });

        input.addEventListener('click', function () {
            if (!dropdown.classList.contains('open')) {
                openDropdown();
            }
            this.select();
        });

        input.addEventListener('input', function () {
            if (!dropdown.classList.contains('open')) {
                dropdown.classList.add('open');
                wrapper.classList.add('is-open');
            }
            renderItems(this.value);
        });

        input.addEventListener('keydown', function (e) {
            const items = dropdown.querySelectorAll('.md-searchable-item');
            const activeItem = dropdown.querySelector('.md-searchable-item.active');
            let activeIdx = Array.from(items).indexOf(activeItem);

            if (e.key === 'ArrowDown') {
                e.preventDefault();
                if (!dropdown.classList.contains('open')) {
                    openDropdown();
                    return;
                }
                if (items.length === 0) return;
                if (activeItem) activeItem.classList.remove('active');
                activeIdx = (activeIdx + 1) % items.length;
                items[activeIdx].classList.add('active');
                items[activeIdx].scrollIntoView({ block: 'nearest' });
            } else if (e.key === 'ArrowUp') {
                e.preventDefault();
                if (!dropdown.classList.contains('open')) {
                    openDropdown();
                    return;
                }
                if (items.length === 0) return;
                if (activeItem) activeItem.classList.remove('active');
                activeIdx = (activeIdx - 1 + items.length) % items.length;
                items[activeIdx].classList.add('active');
                items[activeIdx].scrollIntoView({ block: 'nearest' });
            } else if (e.key === 'Enter') {
                if (dropdown.classList.contains('open') && activeItem) {
                    e.preventDefault();
                    activeItem.dispatchEvent(new MouseEvent('mousedown'));
                }
            } else if (e.key === 'Escape') {
                closeDropdown();
            }
        });

        // Bắt sự kiện click ra ngoài để đóng dropdown
        document.addEventListener('click', function (e) {
            if (!wrapper.contains(e.target)) {
                closeDropdown();
            }
        });

        // Đồng bộ khi select gốc thay đổi giá trị bằng code bên ngoài
        select.addEventListener('change', updateInputTextFromSelect);
    });
}

window.initSearchableSelects = initSearchableSelects;
