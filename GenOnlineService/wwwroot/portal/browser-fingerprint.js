(function () {
	var field = document.getElementById("fp_visitor_id");
	if (!field || !window.FingerprintJS) {
		return;
	}
	// monitoring is off so the library never contacts the vendor
	FingerprintJS.load({ monitoring: false })
		.then(function (agent) { return agent.get(); })
		.then(function (result) { field.value = result.visitorId; })
		.catch(function () { });
})();
