using System.Xml;

namespace CabinetInfirmier.XML;

public class CabinetDOM {

    private XmlDocument doc;
    private XmlNode root;
    private XmlNamespaceManager nsmgr;

    public CabinetDOM(String filename) {
        doc = new XmlDocument();
        doc.Load(filename);
        root = doc.DocumentElement;
        // ici root.Prefix vaut "" parce que cabinet.xml a un namespace par défaut
        // du coup AddNamespace("", uri) va planter (ArgumentException)...
        nsmgr = new XmlNamespaceManager(doc.NameTable);
        nsmgr.AddNamespace(root.Prefix, root.NamespaceURI);
    }

    public String GetNSPrefix() {
        // renvoie "" vu qu'il n'y a pas de préfixe
        return root.Prefix;
    }

    public String GetNSURI() {
        return root.NamespaceURI;
    }

    public XmlNodeList GetXPath(String expression, String nsPrefix, String nsURI) {
        // on ajoute le préfixe "cb" au manager à chaque appel
        nsmgr.AddNamespace(nsPrefix, nsURI);
        // et on lance la requête depuis la racine
        return root.SelectNodes(expression, nsmgr);
    }

    public uint Count(String nomBalise) {
        XmlElement rootElt = (XmlElement) root;
        // attention : GetElementsByTagName(string) compare le nom qualifié,
        // donc si le doc a un préfixe (cb:patient) ça ne trouve rien
        XmlNodeList baliseNL = rootElt.GetElementsByTagName(nomBalise);
        return (uint)baliseNL.Count;
    }

    public bool HasAdresse(String nomParent) {
        // on compte les parents qui ont une adresse avec rue + codePostal + ville
        XmlNodeList adressesNL = GetXPath("//cb:" + nomParent + "/cb:adresse[cb:rue and cb:codePostal and cb:ville]", "cb", GetNSURI());
        // et on compte tous les parents
        XmlNodeList parentsNL = GetXPath("//cb:" + nomParent, "cb", GetNSURI());
        // on compare juste les deux counts : si un parent a 2 adresses et un autre 0, ça passe quand même
        return adressesNL.Count == parentsNL.Count;
    }

    public bool IsNumeroValide(XmlNode patient) {
        XmlElement patientElt = (XmlElement)patient;
        // attention : GetElementsByTagName("numéro") prend TOUS les descendants "numéro",
        // y compris celui de l'adresse. Item(0) marche seulement si le numéro de sécu
        // est avant l'adresse dans le fichier
        String numero = patientElt.GetElementsByTagName("numéro").Item(0).InnerText;
        String sexe = patientElt.GetElementsByTagName("sexe").Item(0).InnerText;
        String naissance = patientElt.GetElementsByTagName("naissance").Item(0).InnerText; // aaaa-mm-jj

        // un numéro de sécu fait 15 chiffres : 13 + clé de 2
        if (numero.Length != 15)
            return false;
        // 1er chiffre : 1 pour un homme, 2 pour une femme
        if (sexe == "M" && numero[0] != '1')
            return false;
        if (sexe == "F" && numero[0] != '2')
            return false;
        // chiffres 2-3 = année, chiffres 4-5 = mois, on compare avec la date de naissance
        if (numero.Substring(1, 2) != naissance.Substring(2, 2))
            return false;
        if (numero.Substring(3, 2) != naissance.Substring(5, 2))
            return false;
        // la clé c'est 97 - (les 13 premiers chiffres modulo 97)
        long debut = Convert.ToInt64(numero.Substring(0, 13));
        long cle = Convert.ToInt64(numero.Substring(13, 2));
        return cle == 97 - debut % 97;
    }

    public bool IsNumeroValide(String nomPatient) {
        // on met le nom direct dans la requête XPath (pas top si le nom a une apostrophe)
        XmlNodeList patientsNL = GetXPath("//cb:patient[cb:nom='" + nomPatient + "']", "cb", GetNSURI());
        // si on ne trouve personne, on renvoie false
        if (patientsNL.Count == 0)
            return false;
        // sinon on vérifie le premier patient trouvé
        return IsNumeroValide(patientsNL.Item(0));
    }

    public bool AreTousNumerosValides() {
        bool tousValides = true;
        XmlElement rootElt = (XmlElement) root;
        // même souci que Count : GetElementsByTagName(string) ignore le namespace
        XmlNodeList patientsNL = rootElt.GetElementsByTagName("patient");
        foreach (XmlNode patient in patientsNL) {
            XmlElement patientElt = (XmlElement)patient;
            if (!IsNumeroValide(patient)) {
                String nom = patientElt.GetElementsByTagName("nom").Item(0).InnerText;
                // on affiche direct dans la console
                Console.WriteLine("  -> numéro invalide pour " + nom);
                tousValides = false;
            }
        }
        return tousValides;
    }

    private XmlElement MakeElement(String nom, String texte) {
        // crée un élément dans le namespace de la racine, avec un nœud texte dedans
        XmlElement elt = doc.CreateElement(root.Prefix, nom, root.NamespaceURI);
        elt.AppendChild(doc.CreateTextNode(texte));
        return elt;
    }

    private XmlElement MakeInfirmier(String nom, String prenom, String id) {
        XmlElement infirmierElt = doc.CreateElement(root.Prefix, "infirmier", root.NamespaceURI);
        infirmierElt.SetAttribute("id", id);
        infirmierElt.AppendChild(MakeElement("nom", nom));
        infirmierElt.AppendChild(MakeElement("prénom", prenom));
        // la photo c'est juste prenom.png, sans enlever les accents ni les espaces
        infirmierElt.AppendChild(MakeElement("photo", prenom + ".png"));
        return infirmierElt;
    }

    public void AddInfirmier(String nom, String prenom) {
        XmlElement rootElt = (XmlElement) root;
        // on cherche l'id le plus grand (si l'attribut id n'est pas un nombre, Convert.ToInt32 plante)
        int idMax = 0;
        XmlNodeList infirmiersNL = rootElt.GetElementsByTagName("infirmier");
        foreach (XmlNode infirmier in infirmiersNL) {
            XmlElement infirmierElt = (XmlElement)infirmier;
            int idExistant = Convert.ToInt32(infirmierElt.GetAttribute("id"));
            if (idExistant > idMax)
                idMax = idExistant;
        }
        // nouvel id = max + 1, sur 3 chiffres
        int nouvelId = idMax + 1;
        String id = nouvelId.ToString();
        if (nouvelId < 10)
            id = "00" + nouvelId;
        else if (nouvelId < 100)
            id = "0" + nouvelId;

        var nouvelInfirmier = MakeInfirmier(nom, prenom, id);
        // si <infirmiers> n'existe pas, le ?. fait que l'ajout est ignoré sans erreur
        var infirmiersLocation = rootElt.GetElementsByTagName("infirmiers").Item(0);
        infirmiersLocation?.AppendChild(nouvelInfirmier);
    }

    private XmlElement MakeAdresse(String etage, String numero, String rue, String codePostal, String ville) {
        XmlElement adresseElt = doc.CreateElement(root.Prefix, "adresse", root.NamespaceURI);
        // étage et numéro sont facultatifs : on ne les ajoute que s'ils sont non null
        if (etage != null)
            adresseElt.AppendChild(MakeElement("étage", etage));
        if (numero != null)
            adresseElt.AppendChild(MakeElement("numéro", numero));
        adresseElt.AppendChild(MakeElement("rue", rue));
        adresseElt.AppendChild(MakeElement("codePostal", codePostal));
        adresseElt.AppendChild(MakeElement("ville", ville));
        return adresseElt;
    }

    private XmlElement MakePatient(String nom, String prenom, String sexe, String naissance, String numeroSecu,
                                   XmlElement adresse) {
        XmlElement patientElt = doc.CreateElement(root.Prefix, "patient", root.NamespaceURI);
        patientElt.AppendChild(MakeElement("nom", nom));
        patientElt.AppendChild(MakeElement("prénom", prenom));
        patientElt.AppendChild(MakeElement("sexe", sexe));
        patientElt.AppendChild(MakeElement("naissance", naissance));
        patientElt.AppendChild(MakeElement("numéro", numeroSecu));
        // l'adresse est déjà construite par MakeAdresse, on l'ajoute direct
        patientElt.AppendChild(adresse);
        return patientElt;
    }

    public void AddPatient(String nom, String prenom, String sexe, String naissance, String numeroSecu,
                           String etage, String numero, String rue, String codePostal, String ville) {
        var adresse = MakeAdresse(etage, numero, rue, codePostal, ville);
        var patient = MakePatient(nom, prenom, sexe, naissance, numeroSecu, adresse);
        XmlElement rootElt = (XmlElement) root;
        // pareil que pour les infirmiers : si <patients> n'existe pas, ?. ignore l'ajout
        var patientsLocation = rootElt.GetElementsByTagName("patients").Item(0);
        patientsLocation?.AppendChild(patient);
    }

    private XmlElement MakeVisite(String date, String intervenant, String id, String type, String cle, String coef) {
        // l'acte porte id, type, cle, coef en attributs
        XmlElement acteElt = doc.CreateElement(root.Prefix, "acte", root.NamespaceURI);
        acteElt.SetAttribute("id", id);
        acteElt.SetAttribute("type", type);
        acteElt.SetAttribute("cle", cle);
        acteElt.SetAttribute("coef", coef);

        // la visite porte date et intervenant, et contient l'acte
        XmlElement visiteElt = doc.CreateElement(root.Prefix, "visite", root.NamespaceURI);
        visiteElt.SetAttribute("date", date);
        visiteElt.SetAttribute("intervenant", intervenant);
        visiteElt.AppendChild(acteElt);
        return visiteElt;
    }

    public void AddVisite(String nomPatient, String date, String intervenant,
                          String id, String type, String cle, String coef) {
        var visite = MakeVisite(date, intervenant, id, type, cle, coef);
        // on cherche le patient par son nom ; si on ne le trouve pas, ?. ignore l'ajout
        var patientLocation = GetXPath("//cb:patient[cb:nom='" + nomPatient + "']", "cb", GetNSURI()).Item(0);
        patientLocation?.AppendChild(visite);
    }

    public void Save(String filename) {
        // on sauvegarde le doc modifié dans le fichier donné (attention, ça peut écraser cabinet.xml)
        doc.Save(filename);
    }
}