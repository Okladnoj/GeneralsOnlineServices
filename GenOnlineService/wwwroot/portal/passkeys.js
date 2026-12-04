// Runs the browser half of a passkey ceremony, then posts the form with the credential the server checks.
for (const form of document.querySelectorAll('form[data-passkey]')) {
	const fail = (message) => {
		const note = form.querySelector('[data-passkey-error]');
		note.textContent = message;
		note.classList.add('gp-error');
		note.hidden = false;
		form.querySelector('button[type="submit"]').disabled = false;
	};

	form.addEventListener('submit', async (event) => {
		if (form.elements.credential.value) {
			return;
		}
		event.preventDefault();

		const creating = form.dataset.passkey === 'create';
		if (!window.PublicKeyCredential || !PublicKeyCredential[creating ? 'parseCreationOptionsFromJSON' : 'parseRequestOptionsFromJSON']) {
			fail(form.dataset.unsupported);
			return;
		}

		form.querySelector('button[type="submit"]').disabled = true;
		try {
			const response = await fetch(form.dataset.options, {
				method: 'POST',
				body: new URLSearchParams(new FormData(form)),
				credentials: 'same-origin'
			});
			if (!response.ok) {
				throw new Error(String(response.status));
			}
			const options = await response.json();
			const credential = creating
				? await navigator.credentials.create({ publicKey: PublicKeyCredential.parseCreationOptionsFromJSON(options) })
				: await navigator.credentials.get({ publicKey: PublicKeyCredential.parseRequestOptionsFromJSON(options) });
			form.elements.credential.value = JSON.stringify(credential);
			form.submit();
		} catch {
			fail(form.dataset.error);
		}
	});
}
