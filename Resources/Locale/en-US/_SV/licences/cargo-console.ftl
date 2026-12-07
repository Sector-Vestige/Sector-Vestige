sv-cargo-console-menu-tab-title-licences = Licences
sv-cargo-console-licence-pending = Pending
sv-cargo-console-licence-approved = Approved

sv-cargo-licence-request-ahelp = [color=yellow]Licence request:[/color] {$requester} ({$account}) asks for the {$licence} on {$station}. Approve or deny it in the licence requests bar.
sv-cargo-licence-approved-radio = Central Command has APPROVED the {$licence}.
sv-cargo-licence-denied-radio = Central Command has DENIED the {$licence}.
sv-cargo-licence-denied-reason-radio = Central Command has DENIED the {$licence}: {$reason}

sv-licence-requests-title = Licence requests ({$count})
sv-licence-requests-requester = Requested by {$requester} at shift time {$time}
sv-licence-requests-detail = {$station} · {$account}
sv-licence-requests-approve = Approve
sv-licence-requests-deny = Deny
sv-licence-requests-reason = Deny reason (optional)

cmd-licence_approve-desc = Approves a pending cargo licence request.
cmd-licence_approve-help = Usage: licence_approve <station NetEntity> <licence id>
cmd-licence_deny-desc = Denies a pending cargo licence request, with an optional reason.
cmd-licence_deny-help = Usage: licence_deny <station NetEntity> <licence id> [reason...]
cmd-licence-not-pending = That licence is not waiting for approval on that station.

sv-cargo-console-licence-denied = Denied
sv-cargo-console-licence-request-line = {$requester} · shift time {$time}

sv-licence-fax-no-reason = No reason given.

# Lines starting with [ must be wrapped in {"..."}, Fluent reads a bare [ as a variant.
sv-licence-fax-pending-name = Licence request: {$licence}
sv-licence-fax-pending-content = [head=2]CENTRAL COMMAND[/head]
    {"[head=3]Cargo Licence Request[/head]"}
    {"[italic]Form CC-LR-01 · Department copy forwarded to Central Command[/italic]"}
    ──────────────────────────
    {"[bold]Licence:[/bold]"} {$licence}
    {"[bold]Department:[/bold]"} {$account}
    {"[bold]Station:[/bold]"} {$station}
    {"[bold]Requested by:[/bold]"} {$requester}
    {"[bold]Shift time:[/bold]"} {$requested}

    {"[bold]Scope of licence:[/bold]"}
    {"[italic]"}{$description}{"[/italic]"}
    ──────────────────────────
    {"[bold]Status:[/bold]"} PENDING REVIEW
    The decision follows on form CC-LR-02.

    {"[head=3]For Central Command use[/head]"}
    Reviewed by: ________________
    Filed under: ________________

sv-licence-fax-approved-name = Licence approved: {$licence}
sv-licence-fax-approved-content = [head=2]CENTRAL COMMAND[/head]
    {"[head=3]Cargo Licence Decision[/head]"}
    {"[italic]Form CC-LR-02 · Answer to request CC-LR-01[/italic]"}
    ──────────────────────────
    {"[bold]Licence:[/bold]"} {$licence}
    {"[bold]Department:[/bold]"} {$account}
    {"[bold]Station:[/bold]"} {$station}
    {"[bold]Requested by:[/bold]"} {$requester}
    {"[bold]Requested at:[/bold]"} shift time {$requested}
    {"[bold]Decided at:[/bold]"} shift time {$time}
    ──────────────────────────
    {"[bold]Decision:[/bold]"} [color=#00be00][bold]APPROVED[/bold][/color]
    The licensed goods are now available on the department's cargo console.

    {"[head=3]For Central Command use[/head]"}
    Filed under: ________________

sv-licence-fax-denied-name = Licence denied: {$licence}
sv-licence-fax-denied-content = [head=2]CENTRAL COMMAND[/head]
    {"[head=3]Cargo Licence Decision[/head]"}
    {"[italic]Form CC-LR-02 · Answer to request CC-LR-01[/italic]"}
    ──────────────────────────
    {"[bold]Licence:[/bold]"} {$licence}
    {"[bold]Department:[/bold]"} {$account}
    {"[bold]Station:[/bold]"} {$station}
    {"[bold]Requested by:[/bold]"} {$requester}
    {"[bold]Requested at:[/bold]"} shift time {$requested}
    {"[bold]Decided at:[/bold]"} shift time {$time}
    ──────────────────────────
    {"[bold]Decision:[/bold]"} [color=#a23e3e][bold]DENIED[/bold][/color]
    {"[bold]Reason:[/bold]"} {$reason}
    The department may submit a new request.

    {"[head=3]For Central Command use[/head]"}
    Filed under: ________________
