using System.Net;
using System.Text;
using System.Xml.Serialization;
using CabinetInfirmier.XML;

namespace CabinetInfirmier;

// Le serveur charge le cabinet depuis un fichier XML (désérialisation),
// puis expose ses informations en HTTP. Il peut aussi renvoyer la page HTML
// d'une infirmière, et recevoir un cabinet sérialisé en XML (POST /cabinet).

public class CabinetServer {

    private const string Prefix = "http://localhost:8080/";
    private const string XmlPath = "./data/xml/cabinet.xml";

    private Cabinet _cabinet; // le modèle servi, mis à jour par le client

    /* Constructeur par défaut */
    public CabinetServer() : this(XmlPath) { }

    /*
     * Construit à partir d'un chemin+filename.
     * Un Cabinet est instancié par désérialisation du fichier xml.
     */
    public CabinetServer(string XmlPath) {
        // Désérialisation du fichier XML au démarrage, via XMLManager
        Console.WriteLine("Reading XML file ...");
        XMLManager<Cabinet> serializer = new XMLManager<Cabinet>();
        _cabinet = serializer.Load(XmlPath);
        Console.WriteLine("Cabinet chargé : " + _cabinet._NomC +
                          " (" + _cabinet._Patients.listePatient.Count + " patients)");
    }

    /*
     * Cette méthode instancie un listener HTTP. 
     */
    public async Task Start() {
        // instancie un listener
        HttpListener listener = new HttpListener();
        // affecte une adresse
        listener.Prefixes.Add(Prefix);
        // démarre le serveur
        listener.Start();
        Console.WriteLine("Serveur démarré sur " + Prefix);
        // démarre la boucle d'écoute
        while (true) {
            // Le contexte récupère les requetes envoyées par le client et recues par le listener
            HttpListenerContext context = await listener.GetContextAsync();
            // prend en charge la requete via HandleRequest(context)
            _ = Task.Run(() => HandleRequest(context)); // traitement non bloquant
        }
    }

    /*
     * Cette méthode gère les requetes et leur répond
     */
    private async Task HandleRequest(HttpListenerContext context) {
        HttpListenerRequest req = context.Request;
        HttpListenerResponse res = context.Response;
        string path = req.Url!.AbsolutePath;

        Console.WriteLine(req.HttpMethod + " " + path);

        try {
            string body;
            string contentType = "text/plain; charset=utf-8";

            switch (path) {

                // --- infos simples ---
                // renvoie le nom du cabinet
                case "/nom":
                    body = _cabinet._NomC;
                    break;

                // renvoie le nombre d'infirmières
                case "/infirmiers/nombre":
                    body = _cabinet._Infirmiers.listeInfirmier.Count.ToString();
                    break;

                // renvoie le nombre de patients
                case "/patients/nombre":
                    body = _cabinet._Patients.listePatient.Count.ToString();
                    break;

                // --- le fichier XML complet, re-sérialisé depuis l'objet ---
                case "/cabinet/xml": {
                    contentType = "application/xml";
                    var xml = new XmlSerializer(typeof(Cabinet));
                    using var writer = new StringWriter();
                    xml.Serialize(writer, _cabinet);
                    body = writer.ToString();
                    break;
                }

                // --- page HTML d'une infirmière : /infirmiere/001, /infirmiere/002 ... ---
                case string p when p.StartsWith("/infirmiere/"): {
                    string id = p.Substring("/infirmiere/".Length); // ex : "002"
                    string htmlPath = "./data/html/infirmiere_" + id + ".html";
                    // transformation XSLT avec le paramètre destinedId
                    XMLUtils.XslTransform(XmlPath, "./data/xslt/cabinet.xsl", htmlPath, "destinedId", id);
                    contentType = "text/html; charset=utf-8";
                    body = File.ReadAllText(htmlPath);
                    break;
                }

                // --- réception d'un cabinet sérialisé ---
                case "/cabinet" when req.HttpMethod == "POST": {
                    using var reader = new StreamReader(req.InputStream, req.ContentEncoding);
                    string raw = await reader.ReadToEndAsync();

                    Cabinet recu;
                    using var stringReader = new StringReader(raw);
                    var xml = new XmlSerializer(typeof(Cabinet));
                    recu = (Cabinet)xml.Deserialize(stringReader)!;

                    // sauvegarde dans le fichier (sérialisation) puis mise à jour du modèle
                    XMLManager<Cabinet> manager = new XMLManager<Cabinet>();
                    manager.Save(XmlPath, recu);
                    _cabinet = recu;

                    body = "OK - cabinet '" + recu._NomC + "' reçu ("
                           + recu._Patients.listePatient.Count + " patients)";
                    break;
                }

                
                // Amélioration 1:  page d'accueil : avant, localhost:8080 tout court donnait une 404
                // on liste les infirmières du cabinet avec un lien vers leur page
                case "/": {
                    contentType = "text/html; charset=utf-8";
                    body = "<html lang='fr'><head><meta charset='UTF-8'/>"
                           + "<title>" + _cabinet._NomC + "</title>"
                           + "<link rel='stylesheet' type='text/css' href='/css/cabinet.css'/>"
                           + "</head><body>"
                           + "<h1>" + _cabinet._NomC + "</h1>"
                           + "<p>Choisissez une infirmière :</p><ul>";
                    foreach (Cabinet.Infirmier inf in _cabinet._Infirmiers.listeInfirmier) {
                        body += "<li><a href='/infirmiere/" + inf._IdI + "'>"
                                + inf._PrenomI + " " + inf._NomI + "</a></li>";
                    }
                    body += "</ul><p>Autres adresses : <a href='/nom'>/nom</a>, "
                            + "<a href='/patients/nombre'>/patients/nombre</a></p>"
                            + "</body></html>";
                    break;
                }
                
                // Amélioration 2 : la feuille de style. La page de l'infirmière demande
                // ../css/cabinet.css, sans ce case le serveur répondait 404 et la page s'affichait sans style
                case string c when c.StartsWith("/css/"): {
                    contentType = "text/css; charset=utf-8";
                    body = File.ReadAllText("./data" + c);
                    break;
                }
                
                // par défaut, génère une erreur car reception d'une mauvaise requete
                default:
                    res.StatusCode = 404;
                    body = "Ressource inconnue : " + path;
                    break;
            }

            byte[] buffer = Encoding.UTF8.GetBytes(body);
            res.ContentType = contentType;
            await res.OutputStream.WriteAsync(buffer, 0, buffer.Length);
        }
        catch (Exception e) {
            res.StatusCode = 500;
            byte[] buffer = Encoding.UTF8.GetBytes("Erreur serveur : " + e.Message);
            await res.OutputStream.WriteAsync(buffer, 0, buffer.Length);
        }
        finally {
            res.Close();
        }
    }
}