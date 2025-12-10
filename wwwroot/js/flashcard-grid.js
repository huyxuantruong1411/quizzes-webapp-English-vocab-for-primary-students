/**
 * Advanced Flashcard Editor (Jupyter Style) - Fix UI
 */
class FlashcardGridManager {
    constructor(containerId, options = {}) {
        this.container = document.getElementById(containerId);
        if (!this.container) throw new Error(`Container "${containerId}" not found`);

        this.options = {
            studySetId: options.studySetId || 0,
            saveUrl: options.saveUrl || '',
            suggestTermUrl: '/Teacher/Flashcards/SuggestTerms',
            suggestDefUrl: '/Teacher/Flashcards/SuggestDefs',
            maxCards: 60,
            ...options
        };

        this.flashcards = [];
        this.deletedIds = [];
        this.nextTempId = -1;
        this.debounceTimer = null;

        this.init();
    }

    init() {
        this.container.innerHTML = `<div id="cards-wrapper" class="flashcard-grid-container"></div>`;
        this.wrapper = document.getElementById('cards-wrapper');
        this.attachGlobalEvents();
    }

    loadFlashcards(data) {
        this.flashcards = data.map(f => ({
            id: f.id,
            term: f.term || '',
            definition: f.definition || '',
            isNew: false,
            isDuplicate: false
        }));
        if (this.flashcards.length === 0) this.addCard(0);
        this.render();
    }

    render() {
        this.wrapper.innerHTML = '';

        this.flashcards.forEach((card, index) => {
            const cardEl = this.createCardElement(card, index);
            this.wrapper.appendChild(cardEl);
            const spacer = this.createSpacer(index + 1);
            this.wrapper.appendChild(spacer);
        });

        this.updateStats();
        this.validateDuplicates();

        // Trigger resize after render
        this.wrapper.querySelectorAll('textarea').forEach(el => this.autoResize(el));
    }

    createCardElement(card, index) {
        const div = document.createElement('div');
        div.className = 'flashcard-cell';
        if (card.isDuplicate) div.classList.add('duplicate-error');
        div.dataset.index = index;

        // NEW HTML STRUCTURE
        div.innerHTML = `
            <div class="cell-grid">
                <div class="cell-index">${index + 1}</div>
                
                <div class="cell-term">
                    <div class="cell-input-group">
                        <label class="cell-label">Term</label>
                        <textarea class="cell-input auto-resize" data-field="term" rows="1" placeholder="Enter term">${this.escapeHtml(card.term)}</textarea>
                        <div class="autocomplete-suggestions"></div>
                        ${card.isDuplicate ? '<div class="text-danger small mt-1">Duplicate term found</div>' : ''}
                    </div>
                </div>

                <div class="cell-def">
                    <div class="cell-input-group">
                        <label class="cell-label">Definition</label>
                        <textarea class="cell-input auto-resize" data-field="definition" rows="1" placeholder="Enter definition">${this.escapeHtml(card.definition)}</textarea>
                        <div class="autocomplete-suggestions"></div>
                    </div>
                </div>

                <div class="cell-toolbar">
                    <button type="button" class="cell-btn move-up" title="Move Up" ${index === 0 ? 'disabled' : ''}>
                        <i class="bi bi-arrow-up"></i>
                    </button>
                    <button type="button" class="cell-btn move-down" title="Move Down" ${index === this.flashcards.length - 1 ? 'disabled' : ''}>
                        <i class="bi bi-arrow-down"></i>
                    </button>
                    <button type="button" class="cell-btn delete" title="Delete">
                        <i class="bi bi-trash"></i>
                    </button>
                </div>
            </div>
        `;

        return div;
    }

    createSpacer(insertIndex) {
        const div = document.createElement('div');
        div.className = 'cell-spacer';
        div.title = 'Insert card here';
        div.innerHTML = `<div class="cell-spacer-btn"><i class="bi bi-plus"></i></div>`;

        div.addEventListener('click', () => {
            if (this.flashcards.length >= this.options.maxCards) {
                if (typeof showToast === 'function') showToast(`Maximum limit of ${this.options.maxCards} cards reached.`, 'warning');
                else alert(`Max limit reached.`);
                return;
            }
            this.addCard(insertIndex);
        });
        return div;
    }

    autoResize(el) {
        el.style.height = 'auto';
        el.style.height = el.scrollHeight + 'px';
    }

    addCard(index) {
        this.flashcards.splice(index, 0, {
            id: this.nextTempId--,
            term: '',
            definition: '',
            isNew: true,
            isDuplicate: false
        });
        this.render();

        setTimeout(() => {
            const newCard = this.wrapper.querySelector(`.flashcard-cell[data-index="${index}"] textarea`);
            if (newCard) newCard.focus();
        }, 50);
    }

    deleteCard(index) {
        const card = this.flashcards[index];
        if (card.id > 0) this.deletedIds.push(card.id);
        this.flashcards.splice(index, 1);
        this.render();
    }

    moveCard(index, direction) {
        if (direction === 'up' && index > 0) {
            [this.flashcards[index], this.flashcards[index - 1]] = [this.flashcards[index - 1], this.flashcards[index]];
        } else if (direction === 'down' && index < this.flashcards.length - 1) {
            [this.flashcards[index], this.flashcards[index + 1]] = [this.flashcards[index + 1], this.flashcards[index]];
        }
        this.render();
    }

    attachGlobalEvents() {
        this.wrapper.addEventListener('input', (e) => {
            if (e.target.classList.contains('cell-input')) {
                this.handleInput(e.target);
            }
        });

        this.wrapper.addEventListener('click', (e) => {
            const btn = e.target.closest('.cell-btn');
            if (!btn) return;
            const cell = btn.closest('.flashcard-cell');
            const index = parseInt(cell.dataset.index);

            if (btn.classList.contains('delete')) this.deleteCard(index);
            if (btn.classList.contains('move-up')) this.moveCard(index, 'up');
            if (btn.classList.contains('move-down')) this.moveCard(index, 'down');
        });

        document.addEventListener('click', (e) => {
            if (!e.target.closest('.cell-input-group')) {
                document.querySelectorAll('.autocomplete-suggestions').forEach(el => el.style.display = 'none');
            }
        });
    }

    handleInput(el) {
        this.autoResize(el);
        const cell = el.closest('.flashcard-cell');
        const index = parseInt(cell.dataset.index);
        const field = el.dataset.field;

        this.flashcards[index][field] = el.value;

        if (this.debounceTimer) clearTimeout(this.debounceTimer);
        this.debounceTimer = setTimeout(() => {
            if (field === 'term') {
                this.validateDuplicates();
                this.fetchSuggestions(el, 'term', el.value);
            } else {
                const termVal = this.flashcards[index].term;
                if (termVal) this.fetchSuggestions(el, 'def', termVal);
            }
        }, 300);
    }

    validateDuplicates() {
        const termMap = {};
        let hasError = false;

        this.flashcards.forEach(c => c.isDuplicate = false);

        this.flashcards.forEach((c, idx) => {
            const t = c.term.trim().toLowerCase();
            if (t) {
                if (termMap[t]) termMap[t].push(idx);
                else termMap[t] = [idx];
            }
        });

        Object.keys(termMap).forEach(key => {
            if (termMap[key].length > 1) {
                hasError = true;
                termMap[key].forEach(idx => {
                    this.flashcards[idx].isDuplicate = true;
                    const el = this.wrapper.querySelector(`.flashcard-cell[data-index="${idx}"]`);
                    if (el) {
                        el.classList.add('duplicate-error');
                        if (!el.querySelector('.text-danger')) {
                            el.querySelector('.cell-term .cell-input-group').insertAdjacentHTML('beforeend', '<div class="text-danger small mt-1">Duplicate term found</div>');
                        }
                    }
                });
            }
        });

        this.flashcards.forEach((c, idx) => {
            if (!c.isDuplicate) {
                const el = this.wrapper.querySelector(`.flashcard-cell[data-index="${idx}"]`);
                if (el) {
                    el.classList.remove('duplicate-error');
                    const err = el.querySelector('.text-danger');
                    if (err) err.remove();
                }
            }
        });

        return hasError;
    }

    async fetchSuggestions(inputEl, type, query) {
        if (!query || query.length < 1) {
            this.closeAutocomplete(inputEl);
            return;
        }

        const url = type === 'term'
            ? `${this.options.suggestTermUrl}?query=${encodeURIComponent(query)}`
            : `${this.options.suggestDefUrl}?term=${encodeURIComponent(query)}`;

        try {
            const res = await fetch(url);
            const data = await res.json();
            this.showAutocomplete(inputEl, data, type);
        } catch (e) {
            console.error(e);
        }
    }

    showAutocomplete(inputEl, items, type) {
        const container = inputEl.nextElementSibling;
        if (!container) return;

        container.innerHTML = '';
        if (!items || items.length === 0) {
            container.style.display = 'none';
            return;
        }

        items.forEach(text => {
            const div = document.createElement('div');
            div.className = 'autocomplete-item';
            div.textContent = text;
            div.addEventListener('click', () => {
                inputEl.value = text;
                this.handleInput(inputEl);

                if (type === 'term') {
                    const row = inputEl.closest('.flashcard-cell');
                    const defInput = row.querySelector('[data-field="definition"]');
                    if (defInput) {
                        defInput.focus();
                        this.fetchSuggestions(defInput, 'def', text);
                    }
                }
                this.closeAutocomplete(inputEl);
            });
            container.appendChild(div);
        });

        container.style.display = 'block';
    }

    closeAutocomplete(inputEl) {
        const container = inputEl.nextElementSibling;
        if (container && container.classList.contains('autocomplete-suggestions')) {
            container.style.display = 'none';
        }
    }

    async saveAll() {
        if (this.flashcards.length > this.options.maxCards) {
            if (typeof showToast === 'function') showToast(`Too many cards! Limit is ${this.options.maxCards}.`, 'error');
            else alert(`Too many cards! Limit is ${this.options.maxCards}.`);
            return;
        }

        if (this.validateDuplicates()) {
            Swal.fire('Validation Error', 'Please fix duplicate terms before saving.', 'error');
            return;
        }

        const validCards = this.flashcards.filter(c => c.term.trim() && c.definition.trim());
        if (validCards.length === 0 && this.deletedIds.length === 0) {
            if (typeof showToast === 'function') showToast('No valid cards to save.', 'warning');
            return;
        }

        const saveData = {
            studySetId: this.options.studySetId,
            flashcards: validCards.map(c => ({
                id: c.id > 0 ? c.id : 0,
                term: c.term.trim(),
                definition: c.definition.trim()
            })),
            deletedIds: this.deletedIds
        };

        const btn = document.getElementById('btn-save-all');
        const originalText = btn.innerHTML;
        btn.disabled = true;
        btn.innerHTML = '<span class="spinner-border spinner-border-sm"></span> Saving...';

        try {
            const response = await fetch(this.options.saveUrl, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]')?.value
                },
                body: JSON.stringify(saveData)
            });
            const res = await response.json();

            if (res.success) {
                if (typeof showToast === 'function') showToast('Saved successfully!', 'success');
                setTimeout(() => location.reload(), 1000);
            } else {
                Swal.fire('Error', res.message, 'error');
                btn.disabled = false;
                btn.innerHTML = originalText;
            }
        } catch (e) {
            Swal.fire('Error', 'Network error.', 'error');
            btn.disabled = false;
            btn.innerHTML = originalText;
        }
    }

    updateStats() {
        const countEl = document.getElementById('flashcard-count');
        if (countEl) countEl.innerText = this.flashcards.length;
    }

    escapeHtml(text) {
        if (!text) return '';
        const div = document.createElement('div');
        div.textContent = text;
        return div.innerHTML;
    }

    async saveAll() {
        // 1. Validate Count (Max 60)
        if (this.flashcards.length > this.options.maxCards) {
            if (typeof showToast === 'function') showToast(`Too many cards! Limit is ${this.options.maxCards}.`, 'error');
            else alert(`Too many cards! Limit is ${this.options.maxCards}.`);
            return;
        }

        // 2. NEW: Validate Min 5 (chỉ tính card chưa bị delete)
        const activeCount = this.flashcards.length;
        if (activeCount < 5) {
            Swal.fire('Validation Error', 'A study set must have at least 5 terms.', 'warning');
            return;
        }

        // 3. Validate Duplicates
        if (this.validateDuplicates()) {
            Swal.fire('Validation Error', 'Please fix duplicate terms before saving.', 'error');
            return;
        }

        // 4. NEW: Validate Empty Fields (Strict: Both Term and Def required)
        const emptyCards = this.flashcards.findIndex(c => !c.term.trim() || !c.definition.trim());
        if (emptyCards !== -1) {
            // Highlight the empty card
            const el = this.wrapper.querySelector(`.flashcard-cell[data-index="${emptyCards}"]`);
            if (el) {
                el.scrollIntoView({ behavior: 'smooth', block: 'center' });
                el.style.border = "2px solid var(--bs-danger)";
                setTimeout(() => el.style.border = "", 2000);
            }
            Swal.fire('Validation Error', 'All terms and definitions must be filled.', 'warning');
            return;
        }

        // Prepare Payload
        const saveData = {
            studySetId: this.options.studySetId,
            flashcards: this.flashcards.map(c => ({
                id: c.id > 0 ? c.id : 0,
                term: c.term.trim(),
                definition: c.definition.trim()
            })),
            deletedIds: this.deletedIds
        };

        const btn = document.getElementById('btn-save-all');
        const originalText = btn.innerHTML;
        btn.disabled = true;
        btn.innerHTML = '<span class="spinner-border spinner-border-sm"></span> Saving...';

        try {
            const response = await fetch(this.options.saveUrl, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]')?.value
                },
                body: JSON.stringify(saveData)
            });
            const res = await response.json();

            if (res.success) {
                if (typeof showToast === 'function') showToast('Saved successfully!', 'success');
                setTimeout(() => location.reload(), 1000);
            } else {
                Swal.fire('Error', res.message, 'error');
                btn.disabled = false;
                btn.innerHTML = originalText;
            }
        } catch (e) {
            Swal.fire('Error', 'Network error.', 'error');
            btn.disabled = false;
            btn.innerHTML = originalText;
        }
    }

    // Helper for Import
    appendImportedCards(newCards) {
        // newCards is array of { term, definition }
        // We need to map them to flashcard objects
        const cardsToAdd = newCards.map(c => ({
            id: this.nextTempId--,
            term: c.term,
            definition: c.definition,
            isNew: true,
            isDuplicate: false
        }));

        // Check for duplicates against existing cards in UI immediately
        const existingTerms = new Set(this.flashcards.map(c => c.term.toLowerCase()));

        cardsToAdd.forEach(c => {
            if (existingTerms.has(c.term.toLowerCase())) {
                c.isDuplicate = true; // Mark as duplicate initially
            }
            this.flashcards.push(c);
        });

        this.render();
        this.updateStats();

        // Scroll to bottom
        setTimeout(() => {
            $('html, body').animate({ scrollTop: $(document).height() }, 'slow');
        }, 100);
    }
}
window.FlashcardGridManager = FlashcardGridManager;