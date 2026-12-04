# ZAP by Checkmarx Scanning Report

ZAP by [Checkmarx](https://checkmarx.com/).


## Summary of Alerts

| Risk Level | Number of Alerts |
| --- | --- |
| High | 0 |
| Medium | 0 |
| Low | 0 |
| Informational | 2 |




## Insights

| Level | Reason | Site | Description | Statistic |
| --- | --- | --- | --- | --- |
| Info | Informational | https://127.0.0.1:5080 | Percentage of responses with status code 2xx | 81 % |
| Info | Informational | https://127.0.0.1:5080 | Percentage of responses with status code 4xx | 18 % |
| Info | Informational | https://127.0.0.1:5080 | Percentage of endpoints with content type text/css | 22 % |
| Info | Informational | https://127.0.0.1:5080 | Percentage of endpoints with content type text/html | 55 % |
| Info | Informational | https://127.0.0.1:5080 | Percentage of endpoints with method GET | 100 % |
| Info | Informational | https://127.0.0.1:5080 | Count of total endpoints | 9    |
| Info | Informational | https://127.0.0.1:5080 | Percentage of slow responses | 54 % |







## Alerts

| Name | Risk Level | Number of Instances |
| --- | --- | --- |
| Re-examine Cache-control Directives | Informational | Systemic |
| Session Management Response Identified | Informational | 1 |




## Alert Detail



### [ Re-examine Cache-control Directives ](https://www.zaproxy.org/docs/alerts/10015/)



##### Informational (Low)

### Description

The cache-control header has not been set properly or is missing, allowing the browser and proxies to cache content. For static assets like css, js, or image files this might be intended, however, the resources should be reviewed to ensure that no sensitive content will be cached.

* URL: https://127.0.0.1:5080
  * Node Name: `https://127.0.0.1:5080`
  * Method: `GET`
  * Parameter: `cache-control`
  * Attack: ``
  * Evidence: `no-store`
  * Other Info: ``
* URL: https://127.0.0.1:5080/Products
  * Node Name: `https://127.0.0.1:5080/Products`
  * Method: `GET`
  * Parameter: `cache-control`
  * Attack: ``
  * Evidence: `no-store`
  * Other Info: ``
* URL: https://127.0.0.1:5080/Products/Details/1
  * Node Name: `https://127.0.0.1:5080/Products/Details/1`
  * Method: `GET`
  * Parameter: `cache-control`
  * Attack: ``
  * Evidence: `no-store`
  * Other Info: ``
* URL: https://127.0.0.1:5080/Products/Details/2
  * Node Name: `https://127.0.0.1:5080/Products/Details/2`
  * Method: `GET`
  * Parameter: `cache-control`
  * Attack: ``
  * Evidence: `no-store`
  * Other Info: ``
* URL: https://127.0.0.1:5080/Products/Details/3
  * Node Name: `https://127.0.0.1:5080/Products/Details/3`
  * Method: `GET`
  * Parameter: `cache-control`
  * Attack: ``
  * Evidence: `no-store`
  * Other Info: ``

Instances: Systemic


### Solution

For secure content, ensure the cache-control HTTP header is set with "no-cache, no-store, must-revalidate". If an asset should be cached consider setting the directives "public, max-age, immutable".

### Reference


* [ https://cheatsheetseries.owasp.org/cheatsheets/Session_Management_Cheat_Sheet.html#web-content-caching ](https://cheatsheetseries.owasp.org/cheatsheets/Session_Management_Cheat_Sheet.html#web-content-caching)
* [ https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/Cache-Control ](https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/Cache-Control)
* [ https://grayduck.mn/2021/09/13/cache-control-recommendations/ ](https://grayduck.mn/2021/09/13/cache-control-recommendations/)


#### CWE Id: [ 525 ](https://cwe.mitre.org/data/definitions/525.html)


#### WASC Id: 13

#### Source ID: 3

### [ Session Management Response Identified ](https://www.zaproxy.org/docs/alerts/10112/)



##### Informational (Medium)

### Description

The given response has been identified as containing a session management token. The 'Other Info' field contains a set of header tokens that can be used in the Header Based Session Management Method. If the request is in a context which has a Session Management Method set to "Auto-Detect" then this rule will change the session management to use the tokens identified.

* URL: https://127.0.0.1:5080/Account/Login
  * Node Name: `https://127.0.0.1:5080/Account/Login`
  * Method: `GET`
  * Parameter: `__Host-LogicStore.Antiforgery`
  * Attack: ``
  * Evidence: `__Host-LogicStore.Antiforgery`
  * Other Info: `cookie:__Host-LogicStore.Antiforgery`


Instances: 1

### Solution

This is an informational alert rather than a vulnerability and so there is nothing to fix.

### Reference


* [ https://www.zaproxy.org/docs/desktop/addons/authentication-helper/session-mgmt-id/ ](https://www.zaproxy.org/docs/desktop/addons/authentication-helper/session-mgmt-id/)



#### Source ID: 3


