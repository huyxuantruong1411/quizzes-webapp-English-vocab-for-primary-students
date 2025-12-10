/**
 * Dual Listbox Component (VERSION 3.2 - With Toast Notifications)
 */
class DualListbox {
    constructor(containerId, options = {}) {
        this.container = document.getElementById(containerId);
        if (!this.container) {
            throw new Error(`Container with id "${containerId}" not found`);
        }

        this.options = {
            availableLabel: options.availableLabel || 'Available Students',
            selectedLabel: options.selectedLabel || 'Selected Students',
            searchPlaceholder: options.searchPlaceholder || 'Search...',
            showClassInfo: options.showClassInfo !== false,
            allClasses: options.allClasses || [],
            ...options
        };

        this.availableItems = [];
        this.selectedItems = [];
        this.selectedAvailable = [];
        this.selectedSelected = [];
        this.transferReasons = {};

        this.init();
    }

    init() {
        this.createHTML();
        this.attachEvents();
    }

    createHTML() {
        this.container.innerHTML = `
            <div class="dual-listbox-container">
                <div class="dual-listbox-panel">
                    <div class="dual-listbox-header">
                        <span>${this.options.availableLabel}</span>
                        <span id="available-count">0</span>
                    </div>
                    
                    <div class="dual-listbox-search dual-listbox-search-with-filter">
                        <select id="available-class-filter" class="dual-listbox-search-control"></select>
                        <input type="text" id="available-search" class="dual-listbox-search-control" placeholder="${this.options.searchPlaceholder}">
                    </div>
                    <ul class="dual-listbox-list" id="available-list"></ul>
                </div>

                <div class="dual-listbox-controls">
                    <button type="button" class="dual-listbox-btn" id="btn-add" title="Add Selected" disabled>
                        <i class="bi bi-arrow-right"></i> Add
                    </button>
                    
                    <button type="button" class="dual-listbox-btn" id="btn-remove" title="Remove Selected" disabled>
                        <i class="bi bi-arrow-left"></i> Remove
                    </button>
                    
                    <button type="button" class="dual-listbox-btn" id="btn-remove-all" title="Remove All" disabled>
                        <i class="bi bi-arrow-left"></i> Remove All
                    </button>

                    <button type="button" class="dual-listbox-btn" id="btn-clear" title="Clear Highlights" disabled>
                        <i class="bi bi-x-circle"></i> Hủy chọn
                    </button>
                </div>

                <div class="dual-listbox-panel">
                    <div class="dual-listbox-header">
                        <span>${this.options.selectedLabel}</span>
                        <span id="selected-count">0</span>
                    </div>
                    <div class="dual-listbox-search">
                        <input type="text" id="selected-search" class="dual-listbox-search-control" placeholder="${this.options.searchPlaceholder}">
                    </div>
                    <ul class="dual-listbox-list" id="selected-list"></ul>
                </div>
            </div>
        `;
    }

    attachEvents() {
        document.getElementById('available-search').addEventListener('input', () => this.filterList('available'));
        document.getElementById('available-class-filter').addEventListener('change', () => this.filterList('available'));
        document.getElementById('selected-search').addEventListener('input', () => this.filterList('selected'));

        document.getElementById('btn-add').addEventListener('click', () => this.handleAddClick());
        document.getElementById('btn-remove').addEventListener('click', () => this.removeSelected());
        document.getElementById('btn-remove-all').addEventListener('click', () => this.removeAll());
        document.getElementById('btn-clear').addEventListener('click', () => this.clearHighlights());

        document.getElementById('available-list').addEventListener('click', (e) => {
            const item = e.target.closest('.dual-listbox-item');
            if (item) this.toggleSelection('available', item);
        });
        document.getElementById('selected-list').addEventListener('click', (e) => {
            const item = e.target.closest('.dual-listbox-item');
            if (item) this.toggleSelection('selected', item);
        });
    }

    populateFilters() {
        const filterDropdown = document.getElementById('available-class-filter');
        if (!filterDropdown) return;

        let html = '<option value="all">All Students</option>';
        html += '<option value="Unassigned">-- Students without Class --</option>';

        if (this.options.allClasses && this.options.allClasses.length > 0) {
            this.options.allClasses.forEach(className => {
                html += `<option value="${this.escapeHtml(className)}">${this.escapeHtml(className)}</option>`;
            });
        }
        filterDropdown.innerHTML = html;
    }

    setData(available, selected = []) {
        this.availableItems = available;
        this.selectedItems = selected;
        this.populateFilters();
        this.render();
    }

    render() {
        this.renderList('available', this.availableItems);
        this.renderList('selected', this.selectedItems);
        this.updateCounts();
        this.updateButtonStates();
    }

    renderList(type, items) {
        const list = document.getElementById(`${type}-list`);
        list.innerHTML = '';

        if (items.length === 0) {
            list.innerHTML = '<li class="dual-listbox-empty">No items</li>';
            return;
        }

        items.forEach(item => {
            const li = document.createElement('li');
            li.className = 'dual-listbox-item';
            li.dataset.id = item.id;
            li.dataset.class = item.currentClass || 'Unassigned';

            let displayText = item.name || item.fullName || item.text;
            let classInfo = '';

            if (this.options.showClassInfo && item.currentClass && item.currentClass !== 'Unassigned') {
                classInfo = `<span class="dual-listbox-item-class">(${item.currentClass})</span>`;
            }

            li.innerHTML = `
                <span class="dual-listbox-item-name">${displayText}</span>
                ${classInfo}
            `;
            list.appendChild(li);
        });
    }

    filterList(type) {
        const list = document.getElementById(`${type}-list`);
        const items = list.querySelectorAll('.dual-listbox-item');
        const searchTerm = document.getElementById(`${type}-search`).value.toLowerCase();

        let classFilter = 'all';
        if (type === 'available') {
            classFilter = document.getElementById('available-class-filter').value;
        }

        items.forEach(item => {
            const text = item.textContent.toLowerCase();
            const itemClass = item.dataset.class;
            const matchesSearch = text.includes(searchTerm);
            let matchesFilter = true;
            if (type === 'available' && classFilter !== 'all') {
                matchesFilter = (itemClass === classFilter);
            }
            item.style.display = (matchesSearch && matchesFilter) ? '' : 'none';
        });
    }

    toggleSelection(type, element) {
        element.classList.toggle('selected');
        const id = element.dataset.id;
        const targetArray = type === 'available' ? this.selectedAvailable : this.selectedSelected;

        const index = targetArray.indexOf(id);
        if (index > -1) targetArray.splice(index, 1);
        else targetArray.push(id);

        this.updateButtonStates();
    }

    // --- CÁC HÀM ACTION CÓ THÔNG BÁO TOAST ---

    clearHighlights() {
        this.selectedAvailable = [];
        this.selectedSelected = [];
        const allSelectedItems = this.container.querySelectorAll('.dual-listbox-item.selected');
        allSelectedItems.forEach(item => item.classList.remove('selected'));
        this.updateButtonStates();

        // TOAST: Hủy chọn
        if (typeof showToast === 'function') showToast('Đã bỏ chọn tất cả.', 'info');
    }

    handleAddClick() {
        const itemsToAdd = this.availableItems.filter(item =>
            this.selectedAvailable.includes(item.id)
        );
        const transferStudents = itemsToAdd.filter(item =>
            item.currentClass && item.currentClass !== 'Unassigned'
        );

        if (transferStudents.length > 1) {
            // Alert chuẩn của trình duyệt cho lỗi nghiêm trọng
            alert("NGHIÊM CẤM: Chỉ được phép chuyển 1 học sinh từ lớp khác sang mỗi lần thực hiện.");
            return;
        }

        if (transferStudents.length === 1) {
            if (itemsToAdd.length > 1) {
                alert("Vui lòng xử lý riêng học sinh chuyển lớp và học sinh mới.");
                return;
            }
            this.showTransferModal(transferStudents[0]);
            return;
        }

        if (itemsToAdd.length > 0) {
            this.performMove(itemsToAdd);
            // TOAST: Thêm thành công
            if (typeof showToast === 'function') showToast(`Đã thêm ${itemsToAdd.length} học sinh vào danh sách lớp.`, 'success');
        }
    }

    showTransferModal(student) {
        const modalEl = document.getElementById('transferReasonModal');
        const nameEl = document.getElementById('transfer-student-name');
        const reasonInput = document.getElementById('transfer-reason');
        const confirmBtn = document.getElementById('btn-confirm-transfer');
        const errorMsg = document.getElementById('reason-error');

        nameEl.innerHTML = `<strong>${student.name}</strong> <br> <span class="text-muted">Đang ở lớp: ${student.currentClass}</span>`;
        reasonInput.value = '';
        errorMsg.style.display = 'none';

        const modal = new bootstrap.Modal(modalEl);
        modal.show();

        // Xóa event cũ để tránh duplicate
        const newBtn = confirmBtn.cloneNode(true);
        confirmBtn.parentNode.replaceChild(newBtn, confirmBtn);

        newBtn.onclick = () => {
            const reason = reasonInput.value.trim();
            if (!reason) {
                errorMsg.style.display = 'block';
                return;
            }
            this.transferReasons[student.id] = reason;
            this.performMove([student]);

            // TOAST: Chuyển lớp thành công
            if (typeof showToast === 'function') showToast(`Đã thêm học sinh chuyển lớp: ${student.name}`, 'success');

            modal.hide();
        };
    }

    performMove(items) {
        items.forEach(item => {
            if (!this.selectedItems.find(s => s.id === item.id)) {
                this.selectedItems.push(item);
            }
            const index = this.availableItems.findIndex(a => a.id === item.id);
            if (index > -1) {
                this.availableItems.splice(index, 1);
            }
        });
        this.selectedAvailable = [];
        this.render();
        this.updateButtonStates();
    }

    removeSelected() {
        const itemsToRemove = this.selectedItems.filter(item =>
            this.selectedSelected.includes(item.id)
        );

        if (itemsToRemove.length > 0) {
            itemsToRemove.forEach(item => {
                if (!this.availableItems.find(a => a.id === item.id)) {
                    this.availableItems.push(item);
                }
                const index = this.selectedItems.findIndex(s => s.id === item.id);
                if (index > -1) {
                    this.selectedItems.splice(index, 1);
                }
                delete this.transferReasons[item.id];
            });
            this.selectedSelected = [];
            this.render();
            this.updateButtonStates();

            // TOAST: Xóa thành công
            if (typeof showToast === 'function') showToast(`Đã loại bỏ ${itemsToRemove.length} học sinh khỏi danh sách lớp.`, 'warning');
        }
    }

    removeAll() {
        const count = this.selectedItems.length;
        if (count > 0) {
            this.availableItems.push(...this.selectedItems);
            this.selectedItems = [];
            this.selectedSelected = [];
            this.transferReasons = {};
            this.render();
            this.updateButtonStates();

            // TOAST: Xóa tất cả
            if (typeof showToast === 'function') showToast(`Đã loại bỏ toàn bộ ${count} học sinh.`, 'warning');
        }
    }

    updateCounts() {
        document.getElementById('available-count').textContent = this.availableItems.length;
        document.getElementById('selected-count').textContent = this.selectedItems.length;
    }

    updateButtonStates() {
        document.getElementById('btn-add').disabled = this.selectedAvailable.length === 0;
        document.getElementById('btn-remove').disabled = this.selectedSelected.length === 0;
        document.getElementById('btn-remove-all').disabled = this.selectedItems.length === 0;

        const hasSelection = this.selectedAvailable.length > 0 || this.selectedSelected.length > 0;
        document.getElementById('btn-clear').disabled = !hasSelection;
    }

    getSelectedIds() {
        return this.selectedItems.map(item => item.id);
    }

    getTransferReasons() {
        return this.transferReasons;
    }

    escapeHtml(text) {
        if (text === null || text === undefined) return '';
        const div = document.createElement('div');
        div.textContent = text;
        return div.innerHTML;
    }
}

window.DualListbox = DualListbox;